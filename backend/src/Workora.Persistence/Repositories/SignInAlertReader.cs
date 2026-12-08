using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads who to alert about a locked account; every query names the organization, since sign-in runs without one.</summary>
public class SignInAlertReader : ISignInAlertReader
{
    private readonly AppDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="SignInAlertReader"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public SignInAlertReader(AppDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<SignInAlertTarget> TargetAsync(int tenantId, int userId, int? employeeId, string permission, CancellationToken cancellationToken = default)
    {
        int? companyId = null;
        if (employeeId is int id)
        {
            companyId = await _dbContext.Set<Employee>().IgnoreQueryFilters().AsNoTracking()
                .Where(e => e.Id == id && e.TenantId == tenantId)
                .Select(e => (int?)e.CompanyId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        companyId ??= await _dbContext.Set<Company>().IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.TenantId == tenantId && !c.IsDeleted)
            .OrderBy(c => c.Id)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var watchers = await _dbContext.Set<User>().IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.Id != userId && u.IsActive && !u.IsDeleted
                        && u.UserRoles.Any(ur => ur.Role.RolePermissions.Any(rp => rp.Permission.Code == permission)))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        return new SignInAlertTarget(companyId, watchers);
    }
}
