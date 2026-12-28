using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for payroll runs and payslips.
/// </summary>
public interface IPayrollRepository : IRepository<PayrollRun>
{
    /// <summary>
    /// Gets the company's regular runs of a month, cancelled ones included, with their branch and without payslips (read only).
    /// A month has one company-wide regular run or one per branch (FR-28.1).
    /// </summary>
    Task<IReadOnlyList<PayrollRun>> GetRegularRunsForPeriodAsync(int companyId, int month, int year, CancellationToken cancellationToken = default);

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
    /// Gets a company's regular runs of a month that are not cancelled (the company-wide run, or one per branch), with payslips,
    /// items and employees (read-only).
    /// </summary>
    Task<IReadOnlyList<PayrollRun>> GetForStatutoryAsync(int companyId, int month, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an employee's payslips for the given periods (inclusive, by year*12+month), with items and run.
    /// </summary>
    Task<IReadOnlyList<Payslip>> GetEmployeePayslipsForPeriodAsync(int employeeId, int fromPeriodIndex, int toPeriodIndex, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the payslips, with items and run, of the same person's earlier records in other companies of the organization (they moved),
    /// for the given periods (inclusive, by year*12+month). Empty for someone who never moved.
    /// </summary>
    Task<IReadOnlyList<Payslip>> GetEarlierRecordPayslipsAsync(int employeeId, int fromPeriodIndex, int toPeriodIndex, CancellationToken cancellationToken = default);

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
