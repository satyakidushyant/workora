using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// EF implementation of <see cref="ISubscriptionRepository"/>. Tenant rows are read through the normal filters
/// and always with an explicit tenant id.
/// </summary>
public sealed class SubscriptionRepository : ISubscriptionRepository
{
    private readonly AppDbContext _db;

    /// <summary>
    /// Initializes a new instance of the <see cref="SubscriptionRepository"/> class.
    /// </summary>
    public SubscriptionRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public Task<SubscriptionPlan?> GetPlanWithModulesAsync(Guid planUuid, CancellationToken cancellationToken = default) =>
        _db.SubscriptionPlans.Include(p => p.Modules).FirstOrDefaultAsync(p => p.Uuid == planUuid, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<SubscriptionPlan>> GetPlansWithModulesAsync(CancellationToken cancellationToken = default) =>
        await _db.SubscriptionPlans.AsNoTracking().Include(p => p.Modules).OrderBy(p => p.Price).ThenBy(p => p.Id).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> IsPlanInUseAsync(int planId, CancellationToken cancellationToken = default) =>
        _db.TenantSubscriptions.IgnoreQueryFilters([QueryFilters.Tenant]).AnyAsync(s => s.PlanId == planId, cancellationToken);

    /// <inheritdoc />
    public Task<bool> AnyOtherActivePlanAsync(int planId, CancellationToken cancellationToken = default) =>
        _db.SubscriptionPlans.AnyAsync(p => p.Id != planId && p.IsActive, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetTenantUuidsOnPlanAsync(int planId, CancellationToken cancellationToken = default) =>
        await _db.TenantSubscriptions
            .IgnoreQueryFilters([QueryFilters.Tenant])
            .Where(s => s.PlanId == planId && s.IsCurrent)
            .Join(_db.Tenants, s => s.TenantId, t => t.Id, (s, t) => t.Uuid)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<TenantSubscription?> GetCurrentAsync(int tenantId, CancellationToken cancellationToken = default) =>
        _db.TenantSubscriptions
            .Include(s => s.Plan)
            .Where(s => s.TenantId == tenantId && s.IsCurrent)
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(TenantSubscription subscription, CancellationToken cancellationToken = default) =>
        await _db.TenantSubscriptions.AddAsync(subscription, cancellationToken);

    /// <inheritdoc />
    public Task<List<TenantModuleOverride>> GetOverridesAsync(int tenantId, CancellationToken cancellationToken = default) =>
        _db.TenantModuleOverrides.Where(o => o.TenantId == tenantId).OrderBy(o => o.ModuleCode).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AddOverrideAsync(TenantModuleOverride moduleOverride, CancellationToken cancellationToken = default) =>
        await _db.TenantModuleOverrides.AddAsync(moduleOverride, cancellationToken);

    /// <inheritdoc />
    public void RemoveOverride(TenantModuleOverride moduleOverride) => _db.TenantModuleOverrides.Remove(moduleOverride);
}
