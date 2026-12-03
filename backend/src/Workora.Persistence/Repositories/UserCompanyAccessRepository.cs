using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository for <see cref="UserCompanyAccess"/> grants.
/// </summary>
public class UserCompanyAccessRepository : IUserCompanyAccessRepository
{
    private readonly AppDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserCompanyAccessRepository"/> class.
    /// </summary>
    public UserCompanyAccessRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserCompanyAccess>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserCompanyAccesses
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.CompanyId)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task ReplaceAsync(int userId, IReadOnlyCollection<int> companyIds, int defaultCompanyId, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.UserCompanyAccesses
            .Where(a => a.UserId == userId)
            .ToListAsync(cancellationToken);

        _dbContext.UserCompanyAccesses.RemoveRange(existing);

        // Flush the deletes first so the (user, company) and default-company unique indexes never clash.
        await _dbContext.SaveChangesAsync(cancellationToken);

        var grants = companyIds
            .Distinct()
            .Select(companyId => UserCompanyAccess.Create(userId, companyId, companyId == defaultCompanyId));

        await _dbContext.UserCompanyAccesses.AddRangeAsync(grants, cancellationToken);
    }
}
