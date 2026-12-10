using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for <see cref="User"/> entities.
/// </summary>
public class UserRepository : GenericRepository<User>, IUserRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public UserRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public override async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<User?> GetPlatformUserAsync(Guid uuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Uuid == uuid && u.TenantId == null, cancellationToken);
    }

    /// <inheritdoc />
    public override async Task<User?> GetByUuidAsync(Guid uuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Uuid == uuid, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsEmailUniqueAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        return !await _dbContext.Users.AnyAsync(u => u.Email == email, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> GetPagedListAsync(int pageNumber, int pageSize, string? searchTerm = null, bool? isActive = null, int? companyId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .AsNoTracking()
            .AsQueryable();

        if (companyId.HasValue)
        {
            // Users belong to a tenant, not to one company: show every user of the company's tenant.
            // The tenant query filter already limits tenant users to their own tenant; this narrows platform queries.
            var cid = companyId.Value;
            var tenantId = await _dbContext.Companies
                .Where(c => c.Id == cid)
                .Select(c => (int?)c.TenantId)
                .FirstOrDefaultAsync(cancellationToken);

            query = query.Where(u => tenantId != null && u.TenantId == tenantId);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(u => u.FirstName.ToLower().Contains(term) ||
                                     u.LastName.ToLower().Contains(term) ||
                                     EF.Property<string>(u, "Email").ToLower().Contains(term));
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        return await query
            .OrderBy(u => u.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetCountAsync(string? searchTerm = null, bool? isActive = null, int? companyId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Users.AsNoTracking().AsQueryable();

        if (companyId.HasValue)
        {
            // Users belong to a tenant, not to one company: show every user of the company's tenant.
            // The tenant query filter already limits tenant users to their own tenant; this narrows platform queries.
            var cid = companyId.Value;
            var tenantId = await _dbContext.Companies
                .Where(c => c.Id == cid)
                .Select(c => (int?)c.TenantId)
                .FirstOrDefaultAsync(cancellationToken);

            query = query.Where(u => tenantId != null && u.TenantId == tenantId);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(u => u.FirstName.ToLower().Contains(term) ||
                                     u.LastName.ToLower().Contains(term) ||
                                     EF.Property<string>(u, "Email").ToLower().Contains(term));
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        return await query.CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> HasOtherSuperAdminAsync(int excludeUserId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users.AnyAsync(u => u.Id != excludeUserId && u.IsActive, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AssignUserRolesAsync(int userId, IEnumerable<int> roleIds, CancellationToken cancellationToken = default)
    {
        var existingUserRoles = await _dbContext.UserRoles
            .Where(ur => ur.UserId == userId)
            .ToListAsync(cancellationToken);

        _dbContext.UserRoles.RemoveRange(existingUserRoles);

        var validRoleIds = await _dbContext.Roles
            .Where(r => roleIds.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var newUserRoles = validRoleIds
            .Select(rId => UserRole.Create(userId, rId))
            .ToList();

        await _dbContext.UserRoles.AddRangeAsync(newUserRoles, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> HasOtherActiveUserInRoleAsync(int tenantId, string roleName, int excludeUserId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users.AnyAsync(u =>
            u.Id != excludeUserId &&
            u.IsActive &&
            u.TenantId == tenantId &&
            u.UserRoles.Any(ur => ur.Role.Name == roleName), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> BumpSecurityVersionForTenantAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var users = await _dbContext.Users
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .Where(u => u.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        foreach (var user in users)
        {
            user.BumpSecurityVersion();
        }

        return users.Count;
    }

    /// <inheritdoc />
    public async Task<int> BumpSecurityVersionForRoleAsync(int roleId, CancellationToken cancellationToken = default)
    {
        var users = await _dbContext.Users
            .Where(u => u.UserRoles.Any(ur => ur.RoleId == roleId))
            .ToListAsync(cancellationToken);

        foreach (var user in users)
        {
            user.BumpSecurityVersion();
        }

        return users.Count;
    }
}
