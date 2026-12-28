using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for <see cref="Role"/> entities.
/// </summary>
public class RoleRepository : GenericRepository<Role>, IRoleRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RoleRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public RoleRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        return await _dbContext.Roles
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .Where(r => r.Name.ToLower() == normalized)
            .OrderBy(r => r.TenantId != null) // shared system role first; names are only unique per tenant
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Role?> GetByIdWithPermissionsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .Include(r => r.UserRoles) // RoleDetailDto.UserCount, same as the list query
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Role?> GetByUuidWithPermissionsAsync(Guid uuid, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .Include(r => r.UserRoles) // RoleDetailDto.UserCount, same as the list query
            .FirstOrDefaultAsync(r => r.Uuid == uuid, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsNameUniqueAsync(string name, int? excludeRoleId = null, CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToLower();
        var query = _dbContext.Roles.AsQueryable();

        if (excludeRoleId.HasValue)
        {
            query = query.Where(r => r.Id != excludeRoleId.Value);
        }

        return !await query.AnyAsync(r => r.Name.ToLower() == normalized, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsInUseAsync(int roleId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserRoles.AnyAsync(ur => ur.RoleId == roleId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Role>> GetPagedListAsync(int pageNumber, int pageSize, string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Roles
            .Include(r => r.UserRoles)
            .Include(r => r.RolePermissions)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(term) || (r.Description != null && r.Description.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(r => r.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetCountAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Roles.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(term) || (r.Description != null && r.Description.ToLower().Contains(term)));
        }

        return await query.CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task SetRolePermissionsAsync(int roleId, IEnumerable<int> permissionIds, CancellationToken cancellationToken = default)
    {
        var existingRolePermissions = await _dbContext.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(cancellationToken);

        _dbContext.RolePermissions.RemoveRange(existingRolePermissions);

        var validPermissionIds = await _dbContext.Permissions
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var newRolePermissions = validPermissionIds
            .Select(pId => RolePermission.Create(roleId, pId))
            .ToList();

        await _dbContext.RolePermissions.AddRangeAsync(newRolePermissions, cancellationToken);
    }
}
