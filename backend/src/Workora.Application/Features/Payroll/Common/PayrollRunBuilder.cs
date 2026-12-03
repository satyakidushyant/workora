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

    /// <summary>
    /// Initializes a new instance of the <see cref="PayrollRunBuilder"/> class.
    /// </summary>
    public PayrollRunBuilder(IEmployeeRepository employeeRepository, ISalaryStructureRepository salaryStructureRepository)
    {
        _employeeRepository = employeeRepository;
        _salaryStructureRepository = salaryStructureRepository;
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
            var items = result.Lines.Select(l => PayslipItem.Create(0, l.Name, l.Code, l.Type, l.Amount)).ToList();

            payslips.Add(Payslip.Create(
                run.Id,
                emp.Id,
                emp.EmployeeCode,
                $"{emp.FirstName} {emp.LastName}".Trim(),
                result.Gross,
                result.Deductions,
                result.Net,
                items));
        }

        run.SetPayslips(payslips);
        return withoutSalary;
    }
}
