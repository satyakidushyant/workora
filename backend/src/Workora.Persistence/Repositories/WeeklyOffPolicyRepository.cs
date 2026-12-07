using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// EF Core repository for <see cref="WeeklyOffPolicy"/>.
/// </summary>
public class WeeklyOffPolicyRepository : GenericRepository<WeeklyOffPolicy>, IWeeklyOffPolicyRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WeeklyOffPolicyRepository"/> class.
    /// </summary>
    public WeeklyOffPolicyRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WeeklyOffPolicy>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<WeeklyOffPolicy>()
            .AsNoTracking()
            .Include(p => p.Branches)
            .Where(p => p.CompanyId == companyId)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<bool> IsNameTakenAsync(int companyId, string name, int? excludeId, CancellationToken cancellationToken = default)
    {
        var lower = name.Trim().ToLower();
        return await _dbContext.Set<WeeklyOffPolicy>()
            .AnyAsync(p => p.CompanyId == companyId && p.Name.ToLower() == lower && (excludeId == null || p.Id != excludeId), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Branch>> GetBranchesForAssignmentAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Branch>().Where(b => b.CompanyId == companyId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<WeeklyOffPolicy?> GetForBranchAsync(int branchId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Branch>()
            .AsNoTracking()
            .Where(b => b.Id == branchId && b.WeeklyOffPolicyId != null)
            .Select(b => b.WeeklyOffPolicy)
            .FirstOrDefaultAsync(cancellationToken);
}
