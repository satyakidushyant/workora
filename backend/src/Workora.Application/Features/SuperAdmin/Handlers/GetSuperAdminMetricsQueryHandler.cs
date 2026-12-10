using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Application.Features.SuperAdmin.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Handlers;

/// <summary>
/// Works out the platform dashboard (FR-02.10, FR-AC.11) from the raw figures of <see cref="IPlatformMetricsReader"/>.
/// </summary>
public class GetSuperAdminMetricsQueryHandler : IRequestHandler<GetSuperAdminMetricsQuery, ApiResponse<SuperAdminMetricsDto>>
{
    /// <summary>Organizations that can use Workora and count toward seats, revenue and module usage.</summary>
    private static readonly TenantStatus[] LiveStatuses = { TenantStatus.Trial, TenantStatus.Active, TenantStatus.PastDue, TenantStatus.Suspended };

    private readonly IPlatformMetricsReader _reader;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSuperAdminMetricsQueryHandler"/> class.
    /// </summary>
    public GetSuperAdminMetricsQueryHandler(IPlatformMetricsReader reader, IDateTimeProvider clock)
    {
        _reader = reader;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SuperAdminMetricsDto>> Handle(GetSuperAdminMetricsQuery request, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var data = await _reader.ReadAsync(now.Add(-PlatformMetricsLimits.FailureWindow), cancellationToken);

        var live = data.Tenants.Where(t => LiveStatuses.Contains(t.Status)).Select(t => t.TenantId).ToHashSet();
        var subscriptions = data.Subscriptions.Where(s => live.Contains(s.TenantId)).ToList();
        var paying = subscriptions.Where(s => s.Status == SubscriptionStatus.Active).ToList();
        int Used(int tenantId) => data.SeatsUsed.GetValueOrDefault(tenantId);

        var metrics = new SuperAdminMetricsDto
        {
            TotalOrganizations = data.Tenants.Count,
            ActiveOrganizations = data.Tenants.Count(t => t.Status is TenantStatus.Trial or TenantStatus.Active or TenantStatus.PastDue),
            SuspendedOrganizations = data.Tenants.Count(t => t.Status == TenantStatus.Suspended),
            TotalSystemUsers = data.OrganizationUsers,
            PlatformStaff = data.PlatformStaff,
            TotalEmployees = live.Sum(Used),
            ActiveSubscriptionPlans = data.ActivePlans,
            OrganizationsByStatus = Enum.GetValues<TenantStatus>()
                .Select(s => new StatusCountDto(s.ToString(), data.Tenants.Count(t => t.Status == s)))
                .Where(s => s.Count > 0)
                .ToList(),
            PayingOrganizations = paying.Count,
            TrialOrganizations = subscriptions.Count(s => s.Status == SubscriptionStatus.Trial),
            MonthlyRecurringRevenue = paying.Sum(MonthlyPrice),
            SeatsSold = subscriptions.Sum(s => s.SeatLimit),
            SeatsUsed = subscriptions.Sum(s => Used(s.TenantId)),
            Plans = subscriptions
                .GroupBy(s => (s.PlanId, s.PlanName))
                .Select(g => new PlanMetricsDto(
                    g.Key.PlanName,
                    g.Count(),
                    g.Where(s => s.Status == SubscriptionStatus.Active).Sum(MonthlyPrice),
                    g.Sum(s => s.SeatLimit),
                    g.Sum(s => Used(s.TenantId))))
                .OrderByDescending(p => p.MonthlyRecurringRevenue)
                .ThenByDescending(p => p.Organizations)
                .ThenBy(p => p.PlanName, StringComparer.Ordinal)
                .ToList(),
            ModuleUsage = ModuleUsage(data, subscriptions),
            Health = Health(data.Outbox, now),
        };

        return ApiResponse<SuperAdminMetricsDto>.Success(metrics, PlatformMessages.SuperAdminMetricsRetrieved);
    }

    /// <summary>A subscription's price for one month: the plan price, or a twelfth of a yearly price.</summary>
    private static decimal MonthlyPrice(PlatformSubscriptionRow s) =>
        Math.Round(s.BillingCycle == SubscriptionBillingCycle.Yearly ? s.Price / 12m : s.Price, 2, MidpointRounding.AwayFromZero);

    /// <summary>Counts, per module, the live organizations that have it: core modules, plus the plan's, plus overrides.</summary>
    private static List<ModuleUsageDto> ModuleUsage(PlatformMetricsData data, IReadOnlyList<PlatformSubscriptionRow> subscriptions)
    {
        var overrides = data.Overrides.ToLookup(o => o.TenantId);
        var counts = ModuleCodes.All.ToDictionary(c => c, _ => 0, StringComparer.Ordinal);
        foreach (var subscription in subscriptions)
        {
            var modules = new HashSet<string>(ModuleCodes.Core, StringComparer.Ordinal);
            modules.UnionWith(data.PlanModules.GetValueOrDefault(subscription.PlanId) ?? Array.Empty<string>());
            foreach (var o in overrides[subscription.TenantId])
            {
                if (o.IsEnabled)
                {
                    modules.Add(o.ModuleCode);
                }
                else if (!ModuleCodes.Core.Contains(o.ModuleCode))
                {
                    modules.Remove(o.ModuleCode);
                }
            }

            foreach (var code in modules.Where(counts.ContainsKey))
            {
                counts[code]++;
            }
        }

        return counts
            .Select(c => new ModuleUsageDto(c.Key, c.Value))
            .OrderByDescending(m => m.Organizations)
            .ThenBy(m => m.ModuleCode, StringComparer.Ordinal)
            .ToList();
    }

    private static PlatformHealthDto Health(PlatformOutboxCounts outbox, DateTimeOffset now)
    {
        int? oldest = outbox.OldestPendingEmail is { } at ? Math.Max(0, (int)(now - at).TotalMinutes) : null;
        return new PlatformHealthDto
        {
            EmailsPending = outbox.EmailsPending,
            EmailsFailed = outbox.EmailsFailed,
            SmsPending = outbox.SmsPending,
            SmsFailed = outbox.SmsFailed,
            OldestPendingEmailMinutes = oldest,
            IsHealthy = outbox.EmailsFailed == 0 && outbox.SmsFailed == 0
                        && (oldest ?? 0) <= PlatformMetricsLimits.StuckEmailMinutes,
        };
    }
}
