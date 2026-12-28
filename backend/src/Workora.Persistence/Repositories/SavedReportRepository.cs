using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reports saved from the report builder.</summary>
public class SavedReportRepository : GenericRepository<SavedReport>, ISavedReportRepository
{
    /// <summary>Initializes a new instance of the <see cref="SavedReportRepository"/> class.</summary>
    public SavedReportRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<(SavedReport Report, string OwnerName)>> GetVisibleAsync(int companyId, int userId, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.Set<SavedReport>().AsNoTracking()
            .Where(r => r.CompanyId == companyId && (r.OwnerUserId == userId || r.IsShared))
            .OrderBy(r => r.Name)
            .Select(r => new
            {
                Report = r,
                Owner = _dbContext.Set<User>().Where(u => u.Id == r.OwnerUserId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.Report, (x.Owner ?? string.Empty).Trim())).ToList();
    }

    /// <inheritdoc />
    public async Task<SavedReport?> GetInCompanyAsync(int companyId, Guid uuid, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<SavedReport>().FirstOrDefaultAsync(r => r.CompanyId == companyId && r.Uuid == uuid, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> NameTakenAsync(int companyId, int ownerUserId, string name, int? exceptId, CancellationToken cancellationToken = default)
    {
        var lower = name.Trim().ToLower();
        return await _dbContext.Set<SavedReport>()
            .AnyAsync(r => r.CompanyId == companyId && r.OwnerUserId == ownerUserId && r.Name.ToLower() == lower && r.Id != (exceptId ?? 0), cancellationToken);
    }
}
