using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <inheritdoc cref="IQrPointRepository"/>
public class QrPointRepository : GenericRepository<QrPoint>, IQrPointRepository
{
    /// <summary>Initializes a new instance of the <see cref="QrPointRepository"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public QrPointRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<QrPoint?> GetByKeyPrefixAsync(string keyPrefix, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<QrPoint>().Include(p => p.Branch).AsNoTracking().FirstOrDefaultAsync(p => p.KeyPrefix == keyPrefix, cancellationToken);

    /// <inheritdoc />
    public async Task<QrPoint?> GetWithBranchAsync(Guid uuid, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<QrPoint>().Include(p => p.Branch).AsNoTracking().FirstOrDefaultAsync(p => p.Uuid == uuid, cancellationToken);

    /// <inheritdoc />
    public async Task<QrPoint?> GetForUpdateAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<QrPoint>().FirstOrDefaultAsync(p => p.Uuid == uuid && p.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<List<QrPoint>> ListAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<QrPoint>().Include(p => p.Branch).Where(p => p.CompanyId == companyId)
            .OrderBy(p => p.Name).AsNoTracking().ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<int> CountAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<QrPoint>().CountAsync(p => p.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> NameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default)
    {
        var lower = name.ToLower();
        return await _dbContext.Set<QrPoint>()
            .AnyAsync(p => p.CompanyId == companyId && p.Name.ToLower() == lower && (excludeId == null || p.Id != excludeId), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, DateTimeOffset>> LastUsedAsync(IReadOnlyCollection<int> pointIds, CancellationToken cancellationToken = default)
    {
        // Two grouped maximums over the indexed point columns of attendance_records.
        var checkIns = await _dbContext.Set<AttendanceRecord>()
            .Where(r => r.CheckInQrPointId != null && pointIds.Contains(r.CheckInQrPointId.Value) && r.CheckInTime != null)
            .GroupBy(r => r.CheckInQrPointId!.Value)
            .Select(g => new { PointId = g.Key, At = g.Max(r => r.CheckInTime!.Value) })
            .AsNoTracking().ToListAsync(cancellationToken);
        var checkOuts = await _dbContext.Set<AttendanceRecord>()
            .Where(r => r.CheckOutQrPointId != null && pointIds.Contains(r.CheckOutQrPointId.Value) && r.CheckOutTime != null)
            .GroupBy(r => r.CheckOutQrPointId!.Value)
            .Select(g => new { PointId = g.Key, At = g.Max(r => r.CheckOutTime!.Value) })
            .AsNoTracking().ToListAsync(cancellationToken);

        var last = new Dictionary<int, DateTimeOffset>();
        foreach (var row in checkIns.Concat(checkOuts))
        {
            if (!last.TryGetValue(row.PointId, out var at) || row.At > at) last[row.PointId] = row.At;
        }

        return last;
    }
}
