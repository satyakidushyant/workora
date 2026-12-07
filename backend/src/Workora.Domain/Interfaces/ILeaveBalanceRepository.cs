using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for managing employee leave balances.
/// </summary>
public interface ILeaveBalanceRepository : IRepository<LeaveBalance>
{
    /// <summary>
    /// Gets all leave balances for an employee in a specific year.
    /// </summary>
    Task<IReadOnlyList<LeaveBalance>> GetBalancesAsync(int employeeId, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific leave balance for an employee and leave type.
    /// </summary>
    Task<LeaveBalance?> GetBalanceAsync(int employeeId, int leaveTypeId, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// A company's balances for a year, tracked for changes.
    /// </summary>
    Task<IReadOnlyList<LeaveBalance>> GetCompanyBalancesAsync(int companyId, int year, CancellationToken cancellationToken = default);

    /// <summary>
    /// A company's employees on its books on a date (hired by then, not yet left).
    /// </summary>
    Task<IReadOnlyList<Employee>> GetEmployeesOnBooksAsync(int companyId, DateOnly date, CancellationToken cancellationToken = default);
}
