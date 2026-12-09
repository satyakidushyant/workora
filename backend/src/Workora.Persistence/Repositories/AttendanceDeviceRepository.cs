using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <inheritdoc cref="IAttendanceDeviceRepository"/>
public class AttendanceDeviceRepository : GenericRepository<AttendanceDevice>, IAttendanceDeviceRepository
{
    public AttendanceDeviceRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<AttendanceDevice?> GetByKeyPrefixAsync(string keyPrefix, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AttendanceDevice>().FirstOrDefaultAsync(d => d.KeyPrefix == keyPrefix, cancellationToken);

    /// <inheritdoc />
    public async Task<List<AttendanceDevice>> ListAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AttendanceDevice>().Include(d => d.Branch).Where(d => d.CompanyId == companyId)
            .OrderBy(d => d.Name).AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<AttendanceDevice?> GetForCompanyAsync(int id, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AttendanceDevice>().Include(d => d.Branch).FirstOrDefaultAsync(d => d.Id == id && d.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<int> CountAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AttendanceDevice>().CountAsync(d => d.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> NameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default)
    {
        var lower = name.ToLower();
        return await _dbContext.Set<AttendanceDevice>()
            .AnyAsync(d => d.CompanyId == companyId && d.Name.ToLower() == lower && (excludeId == null || d.Id != excludeId), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, Employee>> EmployeesByCodeAsync(int companyId, IReadOnlyCollection<string> codes,
        CancellationToken cancellationToken = default)
    {
        var employees = await _dbContext.Set<Employee>().Include(e => e.Branch)
            .Where(e => e.CompanyId == companyId && codes.Contains(e.EmployeeCode)).AsNoTracking().ToListAsync(cancellationToken);
        return employees.ToDictionary(e => e.EmployeeCode, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public async Task<HashSet<(string Code, DateTimeOffset At)>> ExistingPunchesAsync(int companyId, IReadOnlyCollection<string> codes,
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.Set<AttendancePunch>()
            .Where(p => p.CompanyId == companyId && codes.Contains(p.EmployeeCode) && p.PunchedAt >= from && p.PunchedAt <= to)
            .Select(p => new { p.EmployeeCode, p.PunchedAt }).AsNoTracking().ToListAsync(cancellationToken);
        return rows.Select(r => (r.EmployeeCode, r.PunchedAt.ToUniversalTime())).ToHashSet();
    }

    /// <inheritdoc />
    public async Task<List<DateTimeOffset>> AppliedPunchTimesAsync(int employeeId, DateOnly day, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AttendancePunch>()
            .Where(p => p.EmployeeId == employeeId && p.AttendanceDate == day && p.Outcome == PunchOutcome.Applied)
            .Select(p => p.PunchedAt).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AddPunchesAsync(IEnumerable<AttendancePunch> punches, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AttendancePunch>().AddRangeAsync(punches, cancellationToken);

    /// <inheritdoc />
    public async Task<(List<AttendancePunch> Items, int Total)> GetPunchesPagedAsync(int companyId, int? deviceId, PunchOutcome? outcome,
        DateOnly? date, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<AttendancePunch>().Where(p => p.CompanyId == companyId);
        if (deviceId.HasValue) query = query.Where(p => p.DeviceId == deviceId);
        if (outcome.HasValue) query = query.Where(p => p.Outcome == outcome);
        if (date.HasValue) query = query.Where(p => p.AttendanceDate == date);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.Include(p => p.Device).Include(p => p.Employee)
            .OrderByDescending(p => p.PunchedAt).ThenByDescending(p => p.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync(cancellationToken);
        return (items, total);
    }
}
