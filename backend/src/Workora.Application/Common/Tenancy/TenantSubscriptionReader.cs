using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Builds a <see cref="TenantSubscriptionDto"/>: plan, dates, limits, usage and effective modules.
/// </summary>
public sealed class TenantSubscriptionReader : ITenantSubscriptionReader
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IPlanLimitService _planLimits;
    private readonly ITenantSnapshotProvider _snapshots;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantSubscriptionReader"/> class.
    /// </summary>
    public TenantSubscriptionReader(ISubscriptionRepository subscriptions, IPlanLimitService planLimits, ITenantSnapshotProvider snapshots)
    {
        _subscriptions = subscriptions;
        _planLimits = planLimits;
        _snapshots = snapshots;
    }

    /// <summary>Reads the subscription of tenant <paramref name="tenantId"/>.</summary>
    public async Task<TenantSubscriptionDto> ReadAsync(int tenantId, CancellationToken cancellationToken)
    {
        var snapshot = await _snapshots.GetByIdAsync(tenantId, cancellationToken);
        var current = await _subscriptions.GetCurrentAsync(tenantId, cancellationToken);
        var overrides = await _subscriptions.GetOverridesAsync(tenantId, cancellationToken);

        return new TenantSubscriptionDto
        {
            PlanUuid = current?.Plan.Uuid,
            PlanCode = current?.Plan.Code,
            PlanName = current?.Plan.Name,
            Status = current?.Status.ToString(),
            StartDate = current?.StartDate,
            EndDate = current?.EndDate,
            GraceUntil = current?.GraceUntil,
            SeatLimit = current?.SeatLimit,
            SeatsUsed = await _planLimits.CountActiveSeatsAsync(tenantId, cancellationToken),
            CompanyLimit = current?.CompanyLimit,
            CompaniesUsed = snapshot?.Companies.Count ?? 0,
            IsReadOnly = snapshot?.IsReadOnly(DateOnly.FromDateTime(DateTime.UtcNow)) ?? false,
            Modules = snapshot?.Modules.ToList() ?? new List<string>(),
            Overrides = overrides.Select(o => new ModuleOverrideDto(o.ModuleCode, o.IsEnabled)).ToList()
        };
    }
}
