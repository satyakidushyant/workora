using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;
using Workora.Shared.Constants;

namespace Workora.Persistence.Services;

/// <summary>
/// Reads tenant data for request resolution and sign-in, bypassing the tenant filters, and caches it for five minutes.
/// It uses its own <see cref="AppDbContext"/> in the system scope so it never depends on (or changes) the
/// tenant scope of the current request.
/// </summary>
public sealed class TenantSnapshotProvider : ITenantSnapshotProvider
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private readonly DbContextOptions<AppDbContext> _options;
    private readonly ICacheService _cache;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantSnapshotProvider"/> class.
    /// </summary>
    public TenantSnapshotProvider(DbContextOptions<AppDbContext> options, ICacheService cache)
    {
        _options = options;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<TenantInfo?> GetByUuidAsync(Guid tenantUuid, CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<TenantInfo>(UuidKey(tenantUuid), cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        await using var db = CreateContext();
        var tenant = await LoadAsync(db, db.Tenants.Where(t => t.Uuid == tenantUuid), cancellationToken);
        await CacheAsync(tenant, cancellationToken);
        return tenant;
    }

    /// <inheritdoc />
    public async Task<TenantInfo?> GetByIdAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var uuid = await _cache.GetAsync<Guid?>(IdKey(tenantId), cancellationToken);
        if (uuid is { } knownUuid)
        {
            return await GetByUuidAsync(knownUuid, cancellationToken);
        }

        await using var db = CreateContext();
        var tenant = await LoadAsync(db, db.Tenants.Where(t => t.Id == tenantId), cancellationToken);
        await CacheAsync(tenant, cancellationToken);
        return tenant;
    }

    /// <inheritdoc />
    public async Task<int?> GetTenantIdOfCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        return await db.Companies
            .Where(c => c.Id == companyId)
            .Select(c => (int?)c.TenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<UserAccessInfo?> GetUserAccessAsync(Guid userUuid, CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<UserAccessInfo>(UserKey(userUuid), cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        await using var db = CreateContext();
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Uuid == userUuid)
            .Select(u => new { u.Id, u.TenantId, u.EmployeeId, u.SecurityVersion, u.IsActive })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            return null;
        }

        var employeeCompanyId = await db.Employees
            .AsNoTracking()
            .Where(e => e.UserId == user.Id || e.Id == user.EmployeeId)
            .OrderByDescending(e => e.IsActive)
            .Select(e => (int?)e.CompanyId)
            .FirstOrDefaultAsync(cancellationToken);

        var grants = await db.UserCompanyAccesses
            .AsNoTracking()
            .Where(a => a.UserId == user.Id)
            .OrderBy(a => a.CompanyId)
            .Select(a => new CompanyGrant(a.CompanyId, a.IsDefault))
            .ToListAsync(cancellationToken);

        var access = new UserAccessInfo(user.Id, user.TenantId, employeeCompanyId, grants, user.SecurityVersion, user.IsActive);
        await _cache.SetAsync(UserKey(userUuid), access, CacheDuration, cancellationToken);
        return access;
    }

    /// <inheritdoc />
    public Task InvalidateUserAccessAsync(Guid userUuid, CancellationToken cancellationToken = default) =>
        _cache.RemoveAsync(UserKey(userUuid), cancellationToken);

    /// <inheritdoc />
    public async Task InvalidateAsync(Guid tenantUuid, CancellationToken cancellationToken = default)
    {
        await _cache.RemoveAsync(UuidKey(tenantUuid), cancellationToken);
    }

    /// <inheritdoc />
    public async Task InvalidateByIdAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var uuid = await _cache.GetAsync<Guid?>(IdKey(tenantId), cancellationToken);
        if (uuid is null)
        {
            await using var db = CreateContext();
            uuid = await db.Tenants.Where(t => t.Id == tenantId).Select(t => (Guid?)t.Uuid).FirstOrDefaultAsync(cancellationToken);
        }

        if (uuid is { } known)
        {
            await _cache.RemoveAsync(UuidKey(known), cancellationToken);
        }
    }

    private AppDbContext CreateContext() => new(_options, SystemTenantContext.Instance);

    private static async Task<TenantInfo?> LoadAsync(AppDbContext db, IQueryable<Domain.Entities.Tenant> query, CancellationToken cancellationToken)
    {
        var row = await query
            .AsNoTracking()
            .Select(t => new
            {
                t.Id,
                t.Uuid,
                t.Code,
                t.Name,
                t.Status,
                Companies = t.Companies
                    .Where(c => !c.IsDeleted)
                    .Select(c => new TenantCompanyInfo(c.Id, c.Uuid, c.Code, c.Name, c.IsActive))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row == null)
        {
            return null;
        }

        var plan = await db.TenantSubscriptions
            .AsNoTracking()
            .Where(s => s.TenantId == row.Id && s.IsCurrent)
            .OrderByDescending(s => s.Id)
            .Select(s => new
            {
                Info = new TenantPlanInfo(
                    s.PlanId, s.Plan.Code, s.Plan.Name, s.Status, s.StartDate, s.EndDate, s.GraceUntil, s.SeatLimit, s.CompanyLimit),
                Modules = s.Plan.Modules.Select(m => m.ModuleCode).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var overrides = await db.TenantModuleOverrides
            .AsNoTracking()
            .Where(o => o.TenantId == row.Id)
            .Select(o => new { o.ModuleCode, o.IsEnabled })
            .ToListAsync(cancellationToken);

        var modules = new HashSet<string>(ModuleCodes.Core, StringComparer.OrdinalIgnoreCase);
        modules.UnionWith(plan?.Modules ?? new List<string>());
        modules.UnionWith(overrides.Where(o => o.IsEnabled).Select(o => o.ModuleCode));
        modules.ExceptWith(overrides.Where(o => !o.IsEnabled && !ModuleCodes.Core.Contains(o.ModuleCode)).Select(o => o.ModuleCode));

        return new TenantInfo(row.Id, row.Uuid, row.Code, row.Name, row.Status, row.Companies)
        {
            Plan = plan?.Info,
            Modules = modules.OrderBy(m => m, StringComparer.Ordinal).ToList()
        };
    }

    private async Task CacheAsync(TenantInfo? tenant, CancellationToken cancellationToken)
    {
        if (tenant == null)
        {
            return;
        }

        await _cache.SetAsync(UuidKey(tenant.Uuid), tenant, CacheDuration, cancellationToken);
        await _cache.SetAsync<Guid?>(IdKey(tenant.Id), tenant.Uuid, CacheDuration, cancellationToken);
    }

    private static string UuidKey(Guid uuid) => $"p:tenant:{uuid:N}";

    private static string IdKey(int id) => $"p:tenant-id:{id}";

    private static string UserKey(Guid uuid) => UserAccessCacheKey(uuid);

    /// <summary>Gets the cache key of a user's access data.</summary>
    public static string UserAccessCacheKey(Guid userUuid) => $"p:user-access:{userUuid:N}";
}
