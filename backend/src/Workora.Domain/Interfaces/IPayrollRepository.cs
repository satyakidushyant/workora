using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for payroll runs and payslips.
/// </summary>
public interface IPayrollRepository : IRepository<PayrollRun>
{
    /// <summary>
    /// Gets a payroll run by month, year, and company.
    /// </summary>
    Task<PayrollRun?> GetByPeriodAsync(int companyId, int month, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a payroll run with all payslips and itemized breakdowns.
    /// </summary>
    Task<PayrollRun?> GetWithPayslipsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a paginated list of payroll runs.
    /// </summary>
    Task<IReadOnlyList<PayrollRun>> GetPagedRunsAsync(int pageNumber, int pageSize, int? companyId = null, PayrollStatus? status = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets total count of payroll runs.
    /// </summary>
    Task<int> GetRunsCountAsync(int? companyId = null, PayrollStatus? status = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific payslip by ID with all breakdown items.
    /// </summary>
    Task<Payslip?> GetPayslipByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all payslips for an employee.
    /// </summary>
    Task<IReadOnlyList<Payslip>> GetEmployeePayslipsAsync(int employeeId, int? year = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a company's run for a period with payslips, items and employees (read-only).
    /// </summary>
    Task<PayrollRun?> GetForStatutoryAsync(int companyId, int month, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an employee's payslips for the given periods (inclusive, by year*12+month), with items and run.
    /// </summary>
    Task<IReadOnlyList<Payslip>> GetEmployeePayslipsForPeriodAsync(int employeeId, int fromPeriodIndex, int toPeriodIndex, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a company's payslips of approved or disbursed runs for the given periods (inclusive, by year*12+month), with items and run.
    /// </summary>
    Task<IReadOnlyList<Payslip>> GetCompanyPayslipsForPeriodAsync(int companyId, int fromPeriodIndex, int toPeriodIndex, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the month has off-cycle runs that are not cancelled.
    /// </summary>
    Task<bool> HasOffCycleRunsAsync(int companyId, int month, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// The company's employees among the given ids (read only).
    /// </summary>
    Task<IReadOnlyList<Employee>> GetCompanyEmployeesAsync(int companyId, IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts the payslips of each run in <paramref name="runIds"/>.
    /// </summary>
    Task<IReadOnlyDictionary<int, int>> GetPayslipCountsAsync(IReadOnlyCollection<int> runIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// The name of the company's closed financial year that the month falls in, or null when the month is in an open year or in none.
    /// </summary>
    Task<string?> GetClosedFinancialYearNameAsync(int companyId, int year, int month, CancellationToken cancellationToken = default);
}
