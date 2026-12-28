using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Fills a payroll run with one payslip per employee of the run's company (or of its branch, for a branch run) who was employed in the month and has
/// a salary structure assigned for it, including approved overtime, approved expense claims and due loan
/// instalments. Used when a run is created and recalculated, and to check a run is still current before approval.
/// </summary>
public sealed class PayrollRunBuilder : IPayrollRunBuilder
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IExpenseClaimRepository _expenseClaimRepository;
    private readonly IOvertimeRequestRepository _overtimeRepository;
    private readonly ILeaveEncashmentRepository _encashments;
    private readonly ISalaryArrearRepository _arrears;
    private readonly ICompanySettings _settings;
    private readonly IPayrollRepository _payrollRepository;
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ILossOfPayReader _lossOfPay;

    /// <summary>
    /// Initializes a new instance of the <see cref="PayrollRunBuilder"/> class.
    /// </summary>
    public PayrollRunBuilder(
        IEmployeeRepository employeeRepository,
        ISalaryStructureRepository salaryStructureRepository,
        ILoanRepository loanRepository,
        IExpenseClaimRepository expenseClaimRepository,
        IOvertimeRequestRepository overtimeRepository,
        ICompanySettings settings,
        IPayrollRepository payrollRepository,
        ITaxDeclarationRepository declarations,
        ILossOfPayReader lossOfPay,
        ILeaveEncashmentRepository encashments,
        ISalaryArrearRepository arrears)
    {
        _encashments = encashments;
        _arrears = arrears;
        _lossOfPay = lossOfPay;
        _settings = settings;
        _payrollRepository = payrollRepository;
        _declarations = declarations;
        _employeeRepository = employeeRepository;
        _salaryStructureRepository = salaryStructureRepository;
        _loanRepository = loanRepository;
        _expenseClaimRepository = expenseClaimRepository;
        _overtimeRepository = overtimeRepository;
    }

    /// <summary>
    /// The open overtime, claims and instalments of a run's company and month. The entities are tracked so the
    /// caller can mark them paid.
    /// </summary>
    public sealed record Adjustments(
        IReadOnlyList<OvertimeRequest> Overtime,
        IReadOnlyList<ExpenseClaim> Claims,
        IReadOnlyList<LoanEmiSchedule> Instalments,
        IReadOnlyList<LeaveEncashment> Encashments,
        IReadOnlyList<SalaryArrear> Arrears)
    {
        public IEnumerable<PayrollAdjustments.PayableEncashment> EncashmentsFor(int employeeId) =>
            Encashments.Where(e => e.EmployeeId == employeeId).Select(e => new PayrollAdjustments.PayableEncashment(e.Id, e.Days));

        /// <summary>The employee's salary arrears to pay.</summary>
        public IEnumerable<PayrollAdjustments.PayableArrear> ArrearsFor(int employeeId) =>
            Arrears.Where(a => a.EmployeeId == employeeId).Select(a => new PayrollAdjustments.PayableArrear(a.Id, a.Amount));

        /// <summary>The employee's approved, unpaid overtime; <paramref name="daysOff"/> holds the days off and holidays it falls on.</summary>
        public IEnumerable<PayrollAdjustments.PayableOvertime> OvertimeFor(int employeeId, IReadOnlySet<(int EmployeeId, DateOnly Date)>? daysOff = null) =>
            Overtime.Where(o => o.EmployeeId == employeeId).Select(o => new PayrollAdjustments.PayableOvertime(
                o.Id, o.HoursRequested, o.OvertimeDate, daysOff?.Contains((employeeId, o.OvertimeDate)) == true));

        /// <summary>The employee's payable claims.</summary>
        public IEnumerable<PayrollAdjustments.PayableClaim> ClaimsFor(int employeeId) =>
            Claims.Where(c => c.EmployeeId == employeeId).Select(c => new PayrollAdjustments.PayableClaim(c.Id, c.Amount));

        /// <summary>The employee's due instalments.</summary>
        public IEnumerable<PayrollAdjustments.DueInstalment> InstalmentsFor(int employeeId) =>
            Instalments.Where(i => i.LoanRecord.EmployeeId == employeeId)
                .Select(i => new PayrollAdjustments.DueInstalment(i.Id, i.DueDate, i.EmiAmount));
    }

    /// <summary>A calculation of a run: payslips, what each one includes, and the open items it drew on.</summary>
    public sealed record Calculation(
        IReadOnlyList<Payslip> Payslips,
        IReadOnlyDictionary<int, PayrollAdjustments.Outcome> Outcomes,
        Adjustments Open,
        int WithoutSalary);

    /// <summary>
    /// Recalculates every payslip of <paramref name="run"/> (not saved; the caller saves).
    /// </summary>
    /// <returns>The employees employed in the month who have no salary assigned (and so get no payslip).</returns>
    public async Task<int> BuildAsync(PayrollRun run, CancellationToken cancellationToken)
    {
        var calculation = await CalculateAsync(run, cancellationToken);
        run.SetPayslips(calculation.Payslips.ToList());
        return calculation.WithoutSalary;
    }

    /// <summary>
    /// Works out the run's payslips without changing it.
    /// </summary>
    public async Task<Calculation> CalculateAsync(PayrollRun run, CancellationToken cancellationToken)
    {
        var employees = await _employeeRepository.GetExportListAsync(branchId: run.BranchId, companyId: run.CompanyId, cancellationToken: cancellationToken);
        var monthEnd = new DateOnly(run.PeriodYear, run.PeriodMonth, DateTime.DaysInMonth(run.PeriodYear, run.PeriodMonth));
        // Encashments and arrears approved before the month ended (in India) are paid this month.
        var afterMonth = new DateTimeOffset(monthEnd.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5.5)).ToUniversalTime();
        var open = new Adjustments(
            await _overtimeRepository.GetPayableAsync(run.CompanyId, monthEnd, cancellationToken),
            await _expenseClaimRepository.GetPayableAsync(run.CompanyId, cancellationToken),
            await _loanRepository.GetDueEmisAsync(run.CompanyId, monthEnd, cancellationToken),
            await _encashments.GetPayableAsync(run.CompanyId, afterMonth, cancellationToken),
            await _arrears.GetPayableAsync(run.CompanyId, run.PeriodYear * 12 + run.PeriodMonth, afterMonth, cancellationToken));

        var overtimeRules = new PayrollAdjustments.OvertimeRules(
            await _settings.GetAsync(run.CompanyId, CompanySettingCatalog.OvertimeRate, cancellationToken),
            await _settings.GetAsync(run.CompanyId, CompanySettingCatalog.OvertimeFirstRateHours, cancellationToken),
            await _settings.GetAsync(run.CompanyId, CompanySettingCatalog.OvertimeHigherRate, cancellationToken),
            await _settings.GetAsync(run.CompanyId, CompanySettingCatalog.OvertimeDayOffRate, cancellationToken));
        // A branch run pays only that branch's people; a company-wide run pays everyone of the company (FR-28.1).
        var inCompany = PayrollRunScope.Members(employees, run.CompanyId, run.BranchId).ToList();
        // Days off matter only when they have their own overtime rate.
        var byId = inCompany.ToDictionary(e => e.Id);
        var daysOff = overtimeRules.DayOffRate > 0
            ? await _lossOfPay.DaysOffAsync(run.CompanyId,
                open.Overtime.Where(o => byId.ContainsKey(o.EmployeeId)).Select(o => (byId[o.EmployeeId], o.OvertimeDate)).Distinct().ToList(), cancellationToken)
            : null;
        var lossOfPay = await _lossOfPay.ForMonthAsync(run.CompanyId, run.PeriodYear, run.PeriodMonth, inCompany, cancellationToken);
        var payslips = new List<Payslip>();
        var outcomes = new Dictionary<int, PayrollAdjustments.Outcome>();
        var withoutSalary = 0;

        foreach (var emp in inCompany.OrderBy(e => e.EmployeeCode))
        {
            var (employedDays, daysInMonth) = PayrollCalculator.PaidDays(run.PeriodYear, run.PeriodMonth, emp.HireDate, emp.TerminationDate);
            if (employedDays == 0)
            {
                continue;
            }

            // The salary in force on the last day worked in the month.
            var lastDay = monthEnd;
            if (emp.TerminationDate.HasValue && emp.TerminationDate.Value < lastDay)
            {
                lastDay = emp.TerminationDate.Value;
            }

            var assignment = await _salaryStructureRepository.GetActiveEmployeeAssignmentAsync(emp.Id, lastDay, cancellationToken);
            if (assignment?.SalaryStructure == null)
            {
                withoutSalary++;
                continue;
            }

            var components = assignment.SalaryStructure.Components
                .Select(c => new PayrollCalculator.ComponentInput(c.Name, c.Code, c.Type, c.CalculationType, c.DefaultValue, c.Formula, c.IsPfWage, c.IsEsiWage, c.IsTaxable));
            var lop = Math.Min(lossOfPay.GetValueOrDefault(emp.Id), employedDays);
            var paidDays = employedDays - lop;
            var result = PayrollCalculator.Calculate(assignment.BaseSalary, components, paidDays, daysInMonth);
            var adjusted = PayrollAdjustments.Apply(
                result.Gross, result.Deductions, result.Net,
                open.ClaimsFor(emp.Id), open.InstalmentsFor(emp.Id), open.OvertimeFor(emp.Id, daysOff), assignment.BaseSalary, overtimeRules,
                open.EncashmentsFor(emp.Id), open.ArrearsFor(emp.Id));
            outcomes[emp.Id] = adjusted;
            var items = result.Lines.Concat(adjusted.Lines)
                .Select(l => PayslipItem.Create(0, l.Name, l.Code, l.Type, l.Amount)).ToList();
            var deductions = adjusted.Deductions;
            var net = adjusted.Net;

            // Professional tax by the branch's state, unless the salary structure deducts its own.
            var state = emp.Branch?.State;
            if (ProfessionalTax.HasSlabs(state)
                && !assignment.SalaryStructure.Components.Any(c => string.Equals(c.Code, ProfessionalTax.Code, StringComparison.OrdinalIgnoreCase)))
            {
                var tax = ProfessionalTax.Monthly(state, emp.Gender, adjusted.Gross - adjusted.Reimbursement, run.PeriodMonth);
                if (tax > 0)
                {
                    items.Add(PayslipItem.Create(0, ProfessionalTax.Name, ProfessionalTax.Code, ComponentType.Deduction, tax));
                    deductions += tax;
                    net -= tax;
                }
            }

            // Income tax by projection for people working in India, unless the salary structure deducts its own.
            if (ProfessionalTax.InIndia(state)
                && !assignment.SalaryStructure.Components.Any(c => string.Equals(c.Code, IncomeTax.Code, StringComparison.OrdinalIgnoreCase)))
            {
                var (tds, atNoPanRate) = await IncomeTaxAsync(run, emp, new IncomeTax.Pay(
                    adjusted.Gross - adjusted.Reimbursement,
                    items.Where(i => i.ComponentCode == IncomeTax.BasicCode).Sum(i => i.Amount),
                    items.Where(i => i.ComponentCode == IncomeTax.HraCode).Sum(i => i.Amount),
                    items.Where(i => i.ComponentCode == ProfessionalTax.Code).Sum(i => i.Amount),
                    result.NonTaxable), cancellationToken);
                if (tds > 0)
                {
                    items.Add(PayslipItem.Create(0, atNoPanRate ? IncomeTax.NoPanName : IncomeTax.Name, IncomeTax.Code, ComponentType.Deduction, tds));
                    deductions += tds;
                    net -= tds;
                }
            }

            payslips.Add(Payslip.Create(
                run.Id,
                emp.Id,
                emp.EmployeeCode,
                $"{emp.FirstName} {emp.LastName}".Trim(),
                adjusted.Gross,
                deductions,
                net,
                items,
                paidDays,
                lop,
                result.PfWages,
                // Overtime, arrears, encashment and the like are ESI wages too; reimbursements are not.
                result.EsiWages + Math.Max(0m, adjusted.Gross - result.Gross - adjusted.Reimbursement),
                result.NonTaxable));
        }

        return new Calculation(payslips, outcomes, open, withoutSalary);
    }

    // This month's TDS from the financial year's earlier approved payslips and the employee's declaration.
    private async Task<(decimal Tax, bool AtNoPanRate)> IncomeTaxAsync(PayrollRun run, Employee employee, IncomeTax.Pay thisMonth, CancellationToken cancellationToken)
    {
        var year = TaxYear.For(new DateOnly(run.PeriodYear, run.PeriodMonth, 1));
        var (from, _) = TaxYear.PeriodRange(year);
        var earlier = (await _payrollRepository.GetEmployeePayslipsForPeriodAsync(
                employee.Id, from, run.PeriodYear * 12 + run.PeriodMonth - 1, cancellationToken))
            .Where(p => p.PayrollRunId != run.Id && p.PayrollRun.Status is PayrollStatus.Approved or PayrollStatus.Disbursed)
            .ToList();
        // Pay from the person's earlier record in another company of the organization counts too (a move during the year).
        earlier.AddRange((await _payrollRepository.GetEarlierRecordPayslipsAsync(employee.Id, from, run.PeriodYear * 12 + run.PeriodMonth, cancellationToken))
            .Where(p => p.PayrollRun.Status is PayrollStatus.Approved or PayrollStatus.Disbursed));
        var paid = earlier.Aggregate(IncomeTax.Pay.None, (sum, p) => sum.Plus(StatutoryRules.TaxPay(p)));
        var deducted = earlier.Sum(p => StatutoryRules.Amount(p, IncomeTax.Code));

        var (regime, declared) = IncomeTax.For(await _declarations.GetForEmployeeAsync(employee.Id, year, cancellationToken));
        return string.IsNullOrWhiteSpace(employee.Pan)
            ? IncomeTax.MonthlyWithoutPan(regime, paid, thisMonth, run.PeriodMonth, deducted, declared)
            : (IncomeTax.Monthly(regime, paid, thisMonth, run.PeriodMonth, deducted, declared), false);
    }
}
