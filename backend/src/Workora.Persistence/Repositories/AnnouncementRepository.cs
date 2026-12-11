using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <inheritdoc cref="IAnnouncementRepository"/>
public class AnnouncementRepository : GenericRepository<Announcement>, IAnnouncementRepository
{
    /// <summary>Initializes a new instance of the <see cref="AnnouncementRepository"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public AnnouncementRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<Announcement?> GetWithBranchAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Announcement>().Include(a => a.Branch).AsNoTracking()
            .FirstOrDefaultAsync(a => a.Uuid == uuid && a.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<Announcement?> GetForUpdateAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Announcement>().FirstOrDefaultAsync(a => a.Uuid == uuid && a.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Announcement> Items, int TotalCount)> GetPagedAsync(int companyId, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<Announcement>().Where(a => a.CompanyId == companyId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Include(a => a.Branch)
            .OrderByDescending(a => a.StartsOn).ThenByDescending(a => a.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Announcement>> GetCurrentAsync(int companyId, DateOnly today, int? branchId, int take,
        CancellationToken cancellationToken = default) =>
        await Announcement.CurrentFor(_dbContext.Set<Announcement>().Include(a => a.Branch).Where(a => a.CompanyId == companyId), today, branchId)
            .Take(take).AsNoTracking().ToListAsync(cancellationToken);
}
