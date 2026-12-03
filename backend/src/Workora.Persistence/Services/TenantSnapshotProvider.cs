using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;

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
    public async Task<TenantInfo?> GetByUuidAsync(Guid tenantUuid, CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync<TenantInfo>(UuidKey(tenantUuid), ct);
        if (cached != null)
        {
            return cached;
        }

        await using var db = CreateContext();
        var tenant = await LoadAsync(db.Tenants.Where(t => t.Uuid == tenantUuid), ct);
        await CacheAsync(tenant, ct);
        return tenant;
    }

    /// <inheritdoc />
    public async Task<TenantInfo?> GetByIdAsync(int tenantId, CancellationToken ct = default)
    {
        var uuid = await _cache.GetAsync<Guid?>(IdKey(tenantId), ct);
        if (uuid is { } knownUuid)
        {
            return await GetByUuidAsync(knownUuid, ct);
        }

        await using var db = CreateContext();
        var tenant = await LoadAsync(db.Tenants.Where(t => t.Id == tenantId), ct);
        await CacheAsync(tenant, ct);
        return tenant;
    }

    /// <inheritdoc />
    public async Task<int?> GetTenantIdOfCompanyAsync(int companyId, CancellationToken ct = default)
    {
        await using var db = CreateContext();
        return await db.Companies
            .Where(c => c.Id == companyId)
            .Select(c => (int?)c.TenantId)
            .FirstOrDefaultAsync(ct);
    }

    /// <inheritdoc />
    public async Task<UserAccessInfo?> GetUserAccessAsync(Guid userUuid, CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync<UserAccessInfo>(UserKey(userUuid), ct);
        if (cached != null)
        {
            return cached;
        }

        await using var db = CreateContext();
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Uuid == userUuid)
            .Select(u => new { u.Id, u.TenantId, u.EmployeeId })
            .FirstOrDefaultAsync(ct);

        if (user == null)
        {
            return null;
        }

        var employeeCompanyId = await db.Employees
            .AsNoTracking()
            .Where(e => e.UserId == user.Id || e.Id == user.EmployeeId)
            .OrderByDescending(e => e.IsActive)
            .Select(e => (int?)e.CompanyId)
            .FirstOrDefaultAsync(ct);

        var grants = await db.UserCompanyAccesses
            .AsNoTracking()
            .Where(a => a.UserId == user.Id)
            .OrderBy(a => a.CompanyId)
            .Select(a => new CompanyGrant(a.CompanyId, a.IsDefault))
            .ToListAsync(ct);

        var access = new UserAccessInfo(user.Id, user.TenantId, employeeCompanyId, grants);
        await _cache.SetAsync(UserKey(userUuid), access, CacheDuration, ct);
        return access;
    }

    /// <inheritdoc />
    public Task InvalidateUserAccessAsync(Guid userUuid, CancellationToken ct = default) =>
        _cache.RemoveAsync(UserKey(userUuid), ct);

    /// <inheritdoc />
    public async Task InvalidateAsync(Guid tenantUuid, CancellationToken ct = default)
    {
        await _cache.RemoveAsync(UuidKey(tenantUuid), ct);
    }

    private AppDbContext CreateContext() => new(_options, SystemTenantContext.Instance);

    private static async Task<TenantInfo?> LoadAsync(IQueryable<Domain.Entities.Tenant> query, CancellationToken ct)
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
            .FirstOrDefaultAsync(ct);

        return row == null ? null : new TenantInfo(row.Id, row.Uuid, row.Code, row.Name, row.Status, row.Companies);
    }

    private async Task CacheAsync(TenantInfo? tenant, CancellationToken ct)
    {
        if (tenant == null)
        {
            return;
        }

        await _cache.SetAsync(UuidKey(tenant.Uuid), tenant, CacheDuration, ct);
        await _cache.SetAsync<Guid?>(IdKey(tenant.Id), tenant.Uuid, CacheDuration, ct);
    }

    private static string UuidKey(Guid uuid) => $"p:tenant:{uuid:N}";

    private static string IdKey(int id) => $"p:tenant-id:{id}";

    private static string UserKey(Guid uuid) => $"p:user-access:{uuid:N}";

    /// <summary>
    /// A fixed system scope: every tenant filter is bypassed and nothing is stamped.
    /// </summary>
    private sealed class SystemTenantContext : ITenantContext
    {
        public static readonly SystemTenantContext Instance = new();

        public int? TenantId => null;
        public Guid? TenantUuid => null;
        public TenantStatus? TenantStatus => null;
        public int? CompanyId => null;
        public Guid? CompanyUuid => null;
        public IReadOnlyCollection<int> AllowedCompanyIds { get; } = Array.Empty<int>();
        public bool IsPlatformUser => false;
        public bool IsSupportMode => false;
        public bool IsSupportWriteAllowed => false;
        public bool IsSystem => true;
        public bool BypassTenantFilter => true;
        public bool HasTenant => false;
    }
}
