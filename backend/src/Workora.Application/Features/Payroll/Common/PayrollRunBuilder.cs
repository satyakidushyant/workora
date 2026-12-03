using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Fills a payroll run with one payslip per employee of the run's company who was employed in the month and has
/// a salary structure assigned for it. Used when a run is created and when it is recalculated.
/// </summary>
public sealed class PayrollRunBuilder
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ISalaryStructureRepository _salaryStructureRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IExpenseClaimRepository _expenseClaimRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="PayrollRunBuilder"/> class.
    /// </summary>
    public PayrollRunBuilder(
        IEmployeeRepository employeeRepository,
        ISalaryStructureRepository salaryStructureRepository,
        ILoanRepository loanRepository,
        IExpenseClaimRepository expenseClaimRepository)
    {
        _employeeRepository = employeeRepository;
        _salaryStructureRepository = salaryStructureRepository;
        _loanRepository = loanRepository;
        _expenseClaimRepository = expenseClaimRepository;
    }

    /// <summary>
    /// The approved claims and due loan instalments a run can include, per employee. The entities are tracked so
    /// the caller can mark them paid.
    /// </summary>
    public sealed record Adjustments(
        IReadOnlyList<ExpenseClaim> Claims,
        IReadOnlyList<LoanEmiSchedule> Instalments)
    {
        /// <summary>The employee's payable claims.</summary>
        public IEnumerable<PayrollAdjustments.PayableClaim> ClaimsFor(int employeeId) =>
            Claims.Where(c => c.EmployeeId == employeeId).Select(c => new PayrollAdjustments.PayableClaim(c.Id, c.Amount));

        /// <summary>The employee's due instalments.</summary>
        public IEnumerable<PayrollAdjustments.DueInstalment> InstalmentsFor(int employeeId) =>
            Instalments.Where(i => i.LoanRecord.EmployeeId == employeeId)
                .Select(i => new PayrollAdjustments.DueInstalment(i.Id, i.DueDate, i.EmiAmount));
    }

    /// <summary>
    /// Loads the claims and instalments that are open for <paramref name="run"/>'s company and month.
    /// </summary>
    public async Task<Adjustments> LoadAdjustmentsAsync(PayrollRun run, CancellationToken ct)
    {
        var monthEnd = new DateOnly(run.PeriodYear, run.PeriodMonth, DateTime.DaysInMonth(run.PeriodYear, run.PeriodMonth));
        var claims = await _expenseClaimRepository.GetPayableAsync(run.CompanyId, ct);
        var instalments = await _loanRepository.GetDueEmisAsync(run.CompanyId, monthEnd, ct);
        return new Adjustments(claims, instalments);
    }

    /// <summary>
    /// Recalculates every payslip of <paramref name="run"/> (not saved; the caller saves).
    /// </summary>
    /// <returns>The employees employed in the month who have no salary assigned (and so get no payslip).</returns>
    public async Task<int> BuildAsync(PayrollRun run, CancellationToken ct)
    {
        var employees = await _employeeRepository.GetExportListAsync(companyId: run.CompanyId, ct: ct);
        var payslips = new List<Payslip>();
        var withoutSalary = 0;
        var adjustments = await LoadAdjustmentsAsync(run, ct);

        foreach (var emp in employees.Where(e => e.CompanyId == run.CompanyId).OrderBy(e => e.EmployeeCode))
        {
            var (paidDays, daysInMonth) = PayrollCalculator.PaidDays(run.PeriodYear, run.PeriodMonth, emp.HireDate, emp.TerminationDate);
            if (paidDays == 0)
            {
                continue;
            }

            // The salary in force on the last day worked in the month.
            var lastDay = new DateOnly(run.PeriodYear, run.PeriodMonth, daysInMonth);
            if (emp.TerminationDate.HasValue && emp.TerminationDate.Value < lastDay)
            {
                lastDay = emp.TerminationDate.Value;
            }

            var assignment = await _salaryStructureRepository.GetActiveEmployeeAssignmentAsync(emp.Id, lastDay, ct);
            if (assignment?.SalaryStructure == null)
            {
                withoutSalary++;
                continue;
            }

            var components = assignment.SalaryStructure.Components
                .Select(c => new PayrollCalculator.ComponentInput(c.Name, c.Code, c.Type, c.CalculationType, c.DefaultValue));
            var result = PayrollCalculator.Calculate(assignment.BaseSalary, components, paidDays, daysInMonth);
            var adjusted = PayrollAdjustments.Apply(
                result.Gross, result.Deductions, result.Net, adjustments.ClaimsFor(emp.Id), adjustments.InstalmentsFor(emp.Id));
            var items = result.Lines.Concat(adjusted.Lines)
                .Select(l => PayslipItem.Create(0, l.Name, l.Code, l.Type, l.Amount)).ToList();

            payslips.Add(Payslip.Create(
                run.Id,
                emp.Id,
                emp.EmployeeCode,
                $"{emp.FirstName} {emp.LastName}".Trim(),
                adjusted.Gross,
                adjusted.Deductions,
                adjusted.Net,
                items));
        }

        run.SetPayslips(payslips);
        return withoutSalary;
    }
}
