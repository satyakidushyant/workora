using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for holidays.
/// </summary>
public class HolidayRepository : GenericRepository<Holiday>, IHolidayRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HolidayRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public HolidayRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Holiday>> GetHolidaysAsync(int year, int? branchId = null, int? companyId = null, CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, 1, 1);
        var end = new DateOnly(year, 12, 31);

        var query = _dbContext.Set<Holiday>()
            .AsNoTracking()
            .Include(h => h.Branch)
            .Where(h => h.Date >= start && h.Date <= end);

        if (companyId.HasValue)
        {
            query = query.Where(h => h.CompanyId == companyId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(h => h.BranchId == null || h.BranchId == branchId.Value);
        }

        return await query.OrderBy(h => h.Date).ThenBy(h => h.Name).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Holiday?> GetDetailAsync(Guid uuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<Holiday>().Include(h => h.Branch).FirstOrDefaultAsync(h => h.Uuid == uuid, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Holiday?> FindClashAsync(int companyId, DateOnly date, int? branchId, int? excludeId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<Holiday>()
            .AsNoTracking()
            .Where(h => h.CompanyId == companyId && h.Date == date && (excludeId == null || h.Id != excludeId.Value))
            .Where(h => branchId == null || h.BranchId == null || h.BranchId == branchId)
            .OrderBy(h => h.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
