using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for <see cref="FieldVisit"/> and <see cref="FieldGpsPing"/>.
/// </summary>
public class FieldVisitRepository : GenericRepository<FieldVisit>, IFieldVisitRepository
{
    /// <inheritdoc />
    public FieldVisitRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<FieldVisit> Visits(int companyId, int? managerId, int? employeeId, DateTimeOffset from, DateTimeOffset to)
    {
        var query = _dbContext.Set<FieldVisit>().Include(v => v.Employee).Include(v => v.Files)
            .Where(v => v.CompanyId == companyId && v.CheckInTime >= from && v.CheckInTime < to);
        if (managerId.HasValue) query = query.Where(v => v.Employee.ManagerId == managerId);
        if (employeeId.HasValue) query = query.Where(v => v.EmployeeId == employeeId);
        return query;
    }

    /// <inheritdoc />
    public async Task<FieldVisit?> GetDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<FieldVisit>().Include(v => v.Employee).Include(v => v.Files).FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<FieldVisit?> GetOpenVisitAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<FieldVisit>().Include(v => v.Employee).Include(v => v.Files)
            .Where(v => v.EmployeeId == employeeId && v.CheckOutTime == null)
            .OrderByDescending(v => v.CheckInTime).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<FieldVisit>> GetVisitsAsync(int companyId, int? managerId, int? employeeId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken = default) =>
        await Visits(companyId, managerId, employeeId, from, to).OrderBy(v => v.CheckInTime).AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(List<FieldVisit> Items, int Total, decimal Km)> GetVisitsPagedAsync(int companyId, int? managerId, int? employeeId,
        DateTimeOffset from, DateTimeOffset to, string? search, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Visits(companyId, managerId, employeeId, from, to);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(v => EF.Functions.ILike(v.ClientName, term) || EF.Functions.ILike(v.VisitPurpose, term)
                || EF.Functions.ILike(v.Employee.FirstName + " " + v.Employee.LastName, term) || EF.Functions.ILike(v.Employee.EmployeeCode, term));
        }

        var total = await query.CountAsync(cancellationToken);
        var km = total == 0 ? 0 : await query.SumAsync(v => v.DistanceTraveledKm, cancellationToken);
        var items = await query.OrderByDescending(v => v.CheckInTime).ThenByDescending(v => v.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync(cancellationToken);
        return (items, total, km);
    }

    /// <inheritdoc />
    public async Task<List<FieldGpsPing>> GetPingsAsync(int companyId, int? managerId, int? employeeId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<FieldGpsPing>().Include(p => p.Employee)
            .Where(p => p.CompanyId == companyId && p.RecordedAt >= from && p.RecordedAt < to);
        if (managerId.HasValue) query = query.Where(p => p.Employee.ManagerId == managerId);
        if (employeeId.HasValue) query = query.Where(p => p.EmployeeId == employeeId);
        return await query.OrderBy(p => p.RecordedAt).AsNoTracking().ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddPingsAsync(IEnumerable<FieldGpsPing> pings, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<FieldGpsPing>().AddRangeAsync(pings, cancellationToken);
}
