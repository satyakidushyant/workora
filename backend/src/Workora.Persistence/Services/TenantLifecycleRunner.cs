using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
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
    private readonly ITenantDataPurger _purger;
    private readonly bool _autoPurge;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantLifecycleRunner"/> class.
    /// </summary>
    public TenantLifecycleRunner(
        DbContextOptions<AppDbContext> options,
        ITenantSnapshotProvider snapshots,
        ILogger<TenantLifecycleRunner> logger,
        ITenantDataPurger purger,
        IConfiguration configuration)
    {
        _options = options;
        _snapshots = snapshots;
        _logger = logger;
        _purger = purger;
        _autoPurge = !bool.TryParse(configuration["Tenancy:AutoPurge"], out var autoPurge) || autoPurge;
    }

    /// <inheritdoc />
    public async Task<TenantLifecycleResult> RunAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        await using var db = new AppDbContext(_options, SystemTenantContext.Instance);

        var due = await db.TenantSubscriptions
            .Where(s => s.IsCurrent && s.EndDate != null && s.EndDate < today &&
                        (s.Status == SubscriptionStatus.Trial || s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.PastDue))
            .ToListAsync(cancellationToken);

        var purged = await PurgeDueTenantsAsync(db, today, cancellationToken);
        if (due.Count == 0)
        {
            return new TenantLifecycleResult(0, 0, 0, purged);
        }

        var tenantIds = due.Select(s => s.TenantId).Distinct().ToList();
        var tenants = await db.Tenants.Where(t => tenantIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, cancellationToken);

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

        await db.SaveChangesAsync(cancellationToken);

        foreach (var uuid in changed.Distinct())
        {
            await _snapshots.InvalidateAsync(uuid, cancellationToken);
        }

        if (expired + pastDue + suspended > 0)
        {
            _logger.LogInformation(
                "Tenant lifecycle {Today}: {Expired} expired, {PastDue} past due, {Suspended} suspended.",
                today, expired, pastDue, suspended);
        }

        return new TenantLifecycleResult(expired, pastDue, suspended, purged);
    }

    /// <summary>
    /// Purges tenants cancelled at least <see cref="Tenant.PurgeAfterDays"/> days before <paramref name="today"/>
    /// (MultiTenancy_Architecture.md §9.3). Disabled with <c>Tenancy:AutoPurge = false</c>. One failure does not stop the others.
    /// </summary>
    private async Task<int> PurgeDueTenantsAsync(AppDbContext db, DateOnly today, CancellationToken cancellationToken)
    {
        if (!_autoPurge)
        {
            return 0;
        }

        var cutoff = new DateTimeOffset(today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddDays(-Tenant.PurgeAfterDays);
        var dueIds = await db.Tenants
            .Where(t => t.Status == TenantStatus.Cancelled && t.DataPurgedAt == null && t.CancelledAt != null && t.CancelledAt <= cutoff)
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);

        var purged = 0;
        foreach (var tenantId in dueIds)
        {
            try
            {
                await _purger.PurgeAsync(tenantId, cancellationToken);
                purged++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Purging tenant {TenantId} failed; it will be retried on the next run.", tenantId);
            }
        }

        return purged;
    }
}
