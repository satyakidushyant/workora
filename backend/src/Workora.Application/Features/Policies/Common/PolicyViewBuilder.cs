using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Policies.Common;

/// <summary>Builds what the caller sees of policies.</summary>
public sealed class PolicyViewBuilder : IPolicyViewBuilder
{
    private readonly IPolicyRepository _policies;

    /// <summary>Initializes a new instance of the <see cref="PolicyViewBuilder"/> class.</summary>
    public PolicyViewBuilder(IPolicyRepository policies)
    {
        _policies = policies;
    }

    /// <inheritdoc />
    public async Task<PolicyDetailDto> DetailAsync(Policy policy, PolicyActor actor, CancellationToken cancellationToken)
    {
        var current = policy.Current;
        DateTimeOffset? myAt = null;
        int? myVersion = null;
        if (actor.EmployeeId.HasValue)
        {
            var latest = await _policies.GetLatestAcknowledgmentAsync(policy.Id, actor.EmployeeId.Value, cancellationToken);
            myAt = latest?.AcknowledgedAt;
            myVersion = latest?.PolicyVersion.Number;
        }

        int? acknowledged = null, audience = null;
        if (actor.CanManage && current != null && policy.RequiresAcknowledgment)
        {
            var counts = await _policies.CountAcknowledgedAsync(policy.CompanyId, new[] { current.Id }, cancellationToken);
            acknowledged = counts.GetValueOrDefault(current.Id);
            audience = await _policies.CountAudienceAsync(policy.CompanyId, cancellationToken);
        }

        var acknowledgedCurrent = current != null && myVersion == current.Number;
        return PolicyDetailDto.From(policy, actor.CanManage, myAt, myVersion, acknowledged, audience, actor.Actions(policy, acknowledgedCurrent));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PolicyListItemDto>> ListAsync(IReadOnlyList<Policy> policies, PolicyActor actor, int companyId, CancellationToken cancellationToken)
    {
        var currentIds = policies.Select(p => p.Current?.Id).OfType<int>().ToList();
        var mine = actor.EmployeeId.HasValue && currentIds.Count > 0
            ? await _policies.GetAcknowledgedAtAsync(actor.EmployeeId.Value, currentIds, cancellationToken)
            : new Dictionary<int, DateTimeOffset>();
        IReadOnlyDictionary<int, int> acknowledged = new Dictionary<int, int>();
        int? audience = null;
        if (actor.CanManage)
        {
            acknowledged = currentIds.Count > 0 ? await _policies.CountAcknowledgedAsync(companyId, currentIds, cancellationToken) : acknowledged;
            audience = await _policies.CountAudienceAsync(companyId, cancellationToken);
        }

        return policies.Select(p =>
        {
            var current = p.Current;
            DateTimeOffset? myAt = current != null && mine.TryGetValue(current.Id, out var at) ? at : null;
            var asks = actor.CanManage && current != null && p.RequiresAcknowledgment;
            return PolicyListItemDto.From(p, myAt, actor.Actions(p, myAt.HasValue).Acknowledge,
                asks ? acknowledged.GetValueOrDefault(current!.Id) : null, asks ? audience : null);
        }).ToList();
    }
}
