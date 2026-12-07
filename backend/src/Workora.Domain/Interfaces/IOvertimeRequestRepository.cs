using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for <see cref="OvertimeRequest"/> entity.
/// </summary>
public interface IOvertimeRequestRepository : IRepository<OvertimeRequest>
{
    /// <summary>Gets a request with its employee (tracked).</summary>
    Task<OvertimeRequest?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>True when the employee already has a pending or approved request on the date.</summary>
    Task<bool> HasOpenRequestOnAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>The employee's requests, newest first.</summary>
    Task<List<OvertimeRequest>> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>A page of a company's requests; with a manager, only their direct reports'.</summary>
    Task<(IReadOnlyList<OvertimeRequest> Items, int TotalCount, decimal TotalHours)> GetPagedAsync(
        int companyId, OvertimeRequestStatus? status, DateOnly? from, DateOnly? to, int? managerEmployeeId, string? searchTerm,
        int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Approved, unpaid overtime of a company on or before a date (tracked).</summary>
    Task<List<OvertimeRequest>> GetPayableAsync(int companyId, DateOnly upTo, CancellationToken cancellationToken = default);

    /// <summary>Overtime paid by a payroll run (tracked).</summary>
    Task<List<OvertimeRequest>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default);

    /// <summary>Approved overtime of a company worked between two days, with the employee and department (read-only).</summary>
    Task<List<OvertimeRequest>> GetApprovedBetweenAsync(int companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>Requests of a company worked between two days that still wait for approval.</summary>
    Task<int> CountPendingBetweenAsync(int companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>The month and year of each of the given payroll runs.</summary>
    Task<Dictionary<int, (int Month, int Year)>> GetRunPeriodsAsync(IReadOnlyCollection<int> payrollRunIds, CancellationToken cancellationToken = default);
}
