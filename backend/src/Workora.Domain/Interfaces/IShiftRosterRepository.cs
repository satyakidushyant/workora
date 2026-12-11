using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Rotating shift rosters and the employees on them.</summary>
public interface IShiftRosterRepository : IRepository<ShiftRoster>
{
    /// <summary>A company's rosters with their days and shifts, by name.</summary>
    Task<List<ShiftRoster>> ListAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>A roster of the company with its days and shifts.</summary>
    Task<ShiftRoster?> GetAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default);

    /// <summary>A roster of the company with its days (tracked).</summary>
    Task<ShiftRoster?> GetForUpdateAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default);

    /// <summary>Whether another roster of the company has this name (case ignored).</summary>
    Task<bool> NameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default);

    /// <summary>How many employees are on each of the company's rosters on or after <paramref name="today"/>, by roster id.</summary>
    Task<Dictionary<int, int>> CountPeopleAsync(int companyId, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>Whether anyone has ever been on the roster (a cancelled assignment that never took effect does not count).</summary>
    Task<bool> EverUsedAsync(int shiftRosterId, CancellationToken cancellationToken = default);

    /// <summary>Whether anyone is on the roster on or after <paramref name="today"/>.</summary>
    Task<bool> InUseAsync(int shiftRosterId, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>The employees on the roster on or after <paramref name="today"/>, with employee and department, by name.</summary>
    Task<List<EmployeeRoster>> GetPeopleAsync(int shiftRosterId, DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>An employee's roster assignment (tracked), with the roster's days and the employee's department.</summary>
    Task<EmployeeRoster?> GetEmployeeRosterAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>An employee's active roster assignments (tracked) that run on or after <paramref name="from"/>.</summary>
    Task<List<EmployeeRoster>> GetRunningFromAsync(int employeeId, DateOnly from, CancellationToken cancellationToken = default);

    /// <summary>
    /// Active roster assignments (tracked) filled short of <paramref name="until"/> that have not ended before
    /// <paramref name="today"/>, with the roster's days.
    /// </summary>
    Task<List<EmployeeRoster>> GetDueForFillAsync(DateOnly today, DateOnly until, CancellationToken cancellationToken = default);

    /// <summary>The employees' active roster assignments that overlap the dates, with the roster's days.</summary>
    Task<List<EmployeeRoster>> GetOverlappingAsync(int companyId, IReadOnlyCollection<int> employeeIds, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a roster assignment.</summary>
    Task AddEmployeeRosterAsync(EmployeeRoster employeeRoster, CancellationToken cancellationToken = default);

    /// <summary>The company's employees with these ids.</summary>
    Task<List<Employee>> GetEmployeesAsync(int companyId, IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default);

    /// <summary>The company's employees who have not left, optionally of one department, with their department, by name.</summary>
    Task<List<Employee>> GetCurrentEmployeesAsync(int companyId, int? departmentId, CancellationToken cancellationToken = default);
}
