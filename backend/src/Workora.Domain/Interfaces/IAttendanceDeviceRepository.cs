using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Attendance devices and the punches they send.</summary>
public interface IAttendanceDeviceRepository : IGenericRepository<AttendanceDevice>
{
    /// <summary>The device whose key has this lookup part (run in system scope: the key says which organization).</summary>
    Task<AttendanceDevice?> GetByKeyPrefixAsync(string keyPrefix, CancellationToken cancellationToken = default);

    /// <summary>A company's devices with their branch, by name.</summary>
    Task<List<AttendanceDevice>> ListAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>A device of the company, with its branch.</summary>
    Task<AttendanceDevice?> GetForCompanyAsync(int id, int companyId, CancellationToken cancellationToken = default);

    /// <summary>How many devices the company has.</summary>
    Task<int> CountAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Whether another device of the company has this name (case ignored).</summary>
    Task<bool> NameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default);

    /// <summary>The company's employees with these codes, with their branch.</summary>
    Task<Dictionary<string, Employee>> EmployeesByCodeAsync(int companyId, IReadOnlyCollection<string> codes,
        CancellationToken cancellationToken = default);

    /// <summary>Punches already received for these codes between two moments, as code and time.</summary>
    Task<HashSet<(string Code, DateTimeOffset At)>> ExistingPunchesAsync(int companyId, IReadOnlyCollection<string> codes, DateTimeOffset from,
        DateTimeOffset to, CancellationToken cancellationToken = default);

    /// <summary>Times of the punches already applied to an employee's day.</summary>
    Task<List<DateTimeOffset>> AppliedPunchTimesAsync(int employeeId, DateOnly day, CancellationToken cancellationToken = default);

    /// <summary>Adds received punches.</summary>
    Task AddPunchesAsync(IEnumerable<AttendancePunch> punches, CancellationToken cancellationToken = default);

    /// <summary>A page of the company's punches, newest first, with device and employee.</summary>
    Task<(List<AttendancePunch> Items, int Total)> GetPunchesPagedAsync(int companyId, int? deviceId, PunchOutcome? outcome, DateOnly? date,
        int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
