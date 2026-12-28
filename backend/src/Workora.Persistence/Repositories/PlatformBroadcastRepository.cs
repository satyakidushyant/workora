using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Persistence.Repositories;

/// <summary>Repository implementation for <see cref="PlatformBroadcast"/>.</summary>
public class PlatformBroadcastRepository : GenericRepository<PlatformBroadcast>, IPlatformBroadcastRepository
{
    /// <inheritdoc />
    public PlatformBroadcastRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<(List<PlatformBroadcast> Items, int Total)> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<PlatformBroadcast>().AsNoTracking();
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(b => b.SentAt).ThenByDescending(b => b.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<List<BroadcastTenant>> GetTenantsAsync(IReadOnlyCollection<Guid>? uuids, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<Tenant>().AsNoTracking().Where(t => t.Status != TenantStatus.Cancelled && t.DataPurgedAt == null);
        if (uuids != null) query = query.Where(t => uuids.Contains(t.Uuid));
        return await query.OrderBy(t => t.Name)
            .Select(t => new BroadcastTenant(t.Id, t.Uuid, t.Name, t.Code, t.Status)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Dictionary<int, (Guid Uuid, string Name)>> GetTenantNamesAsync(IReadOnlyCollection<int> tenantIds, CancellationToken cancellationToken = default)
    {
        if (tenantIds.Count == 0) return new Dictionary<int, (Guid Uuid, string Name)>();
        var rows = await _dbContext.Set<Tenant>().AsNoTracking().Where(t => tenantIds.Contains(t.Id))
            .Select(t => new { t.Id, t.Uuid, t.Name }).ToListAsync(cancellationToken);
        return rows.ToDictionary(t => t.Id, t => (t.Uuid, t.Name));
    }

    /// <inheritdoc />
    public async Task<List<BroadcastRecipient>> GetTenantAdminsAsync(IReadOnlyCollection<int> tenantIds, CancellationToken cancellationToken = default)
    {
        if (tenantIds.Count == 0) return new List<BroadcastRecipient>();
        var users = await _dbContext.Set<User>().AsNoTracking()
            .Where(u => u.IsActive && u.TenantId != null && tenantIds.Contains(u.TenantId.Value)
                && u.UserRoles.Any(ur => ur.Role.Name == RoleNames.TenantAdmin))
            .OrderBy(u => u.TenantId).ThenBy(u => u.Id)
            .Select(u => new { TenantId = u.TenantId!.Value, u.Id, u.Email, u.FirstName, u.LastName })
            .ToListAsync(cancellationToken);
        return users.Select(u => new BroadcastRecipient(u.TenantId, u.Id,
            u.Email == null || string.IsNullOrWhiteSpace(u.Email.Value) ? null : u.Email.Value, $"{u.FirstName} {u.LastName}".Trim())).ToList();
    }
}

