using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;

namespace Workora.Persistence.Services;

/// <summary>
/// Moves tenants through the date-driven lifecycle states. Uses its own system-scope context: this is a
/// platform-wide job, and each change touches exactly one tenant's rows.
/// </summary>
public sealed class TenantLifecycleRunner : ITenantLifecycleRunner
{
    private const string GraceOverReason = "Subscription payment overdue (grace period ended).";

    private readonly DbContextOptions<AppDbContext> _options;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly ILogger<TenantLifecycleRunner> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantLifecycleRunner"/> class.
    /// </summary>
    public TenantLifecycleRunner(DbContextOptions<AppDbContext> options, ITenantSnapshotProvider snapshots, ILogger<TenantLifecycleRunner> logger)
    {
        _options = options;
        _snapshots = snapshots;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TenantLifecycleResult> RunAsync(DateOnly today, CancellationToken ct = default)
    {
        await using var db = new AppDbContext(_options, SystemTenantContext.Instance);

        var due = await db.TenantSubscriptions
            .Where(s => s.IsCurrent && s.EndDate != null && s.EndDate < today &&
                        (s.Status == SubscriptionStatus.Trial || s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.PastDue))
            .ToListAsync(ct);

        if (due.Count == 0)
        {
            return new TenantLifecycleResult(0, 0, 0);
        }

        var tenantIds = due.Select(s => s.TenantId).Distinct().ToList();
        var tenants = await db.Tenants.Where(t => tenantIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, ct);

        int expired = 0, pastDue = 0, suspended = 0;
        var changed = new List<Guid>();

        foreach (var subscription in due)
        {
            if (!tenants.TryGetValue(subscription.TenantId, out var tenant) ||
                tenant.Status is TenantStatus.Cancelled or TenantStatus.Provisioning)
            {
                continue;
            }

            switch (subscription.Advance(today))
            {
                case SubscriptionTransition.Expire when tenant.Status == TenantStatus.Trial:
                    tenant.Expire();
                    expired++;
                    changed.Add(tenant.Uuid);
                    break;

                case SubscriptionTransition.PastDue when tenant.Status == TenantStatus.Active:
                    tenant.MarkPastDue();
                    pastDue++;
                    changed.Add(tenant.Uuid);
                    break;

                case SubscriptionTransition.Suspend when tenant.Status is TenantStatus.Active or TenantStatus.PastDue:
                    tenant.Suspend(GraceOverReason);
                    suspended++;
                    changed.Add(tenant.Uuid);
                    break;

                case SubscriptionTransition.Expire:
                case SubscriptionTransition.PastDue:
                case SubscriptionTransition.Suspend:
                    // The subscription row changed; the tenant was already in a later state.
                    changed.Add(tenant.Uuid);
                    break;
            }
        }

        await db.SaveChangesAsync(ct);

        foreach (var uuid in changed.Distinct())
        {
            await _snapshots.InvalidateAsync(uuid, ct);
        }

        if (expired + pastDue + suspended > 0)
        {
            _logger.LogInformation(
                "Tenant lifecycle {Today}: {Expired} expired, {PastDue} past due, {Suspended} suspended.",
                today, expired, pastDue, suspended);
        }

        return new TenantLifecycleResult(expired, pastDue, suspended);
    }
}
