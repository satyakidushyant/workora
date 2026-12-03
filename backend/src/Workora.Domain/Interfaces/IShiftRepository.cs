using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for <see cref="Shift"/> and shift assignment operations.
/// </summary>
public interface IShiftRepository : IRepository<Shift>
{
    /// <summary>
    /// Gets all shifts for a company.
    /// </summary>
    Task<IReadOnlyList<Shift>> GetByCompanyIdAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a shift code is unique within a company.
    /// </summary>
    Task<bool> IsCodeUniqueAsync(int companyId, string code, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a paginated list of shifts.
    /// </summary>
    Task<IReadOnlyList<Shift>> GetPagedListAsync(int pageNumber, int pageSize, string? searchTerm = null, int? companyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets total count of shifts matching filters.
    /// </summary>
    Task<int> GetCountAsync(string? searchTerm = null, int? companyId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the currently active shift assignment for an employee on a given date.
    /// </summary>
    Task<EmployeeShiftAssignment?> GetActiveAssignmentAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns a shift to an employee.
    /// </summary>
    Task AssignShiftAsync(EmployeeShiftAssignment assignment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an employee's assignments (tracked) that are still running on or after <paramref name="from"/>.
    /// </summary>
    Task<IReadOnlyList<EmployeeShiftAssignment>> GetOpenAssignmentsAsync(int employeeId, DateOnly from, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the assignments of a company's employees that overlap the date range, with employee and shift.
    /// </summary>
    Task<IReadOnlyList<EmployeeShiftAssignment>> GetRosterAsync(int companyId, DateOnly start, DateOnly end, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the assignment in force on <paramref name="date"/> for each of the given employees, with the shift.
    /// </summary>
    Task<IReadOnlyList<EmployeeShiftAssignment>> GetAssignmentsOnDateAsync(IReadOnlyCollection<int> employeeIds, DateOnly date, CancellationToken cancellationToken = default);
}
