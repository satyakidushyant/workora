using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Policies.Common;

/// <summary>Builds what the caller sees of policies: their own acknowledgment and, for HR, how many acknowledged.</summary>
public interface IPolicyViewBuilder
{
    /// <summary>One policy in full.</summary>
    Task<PolicyDetailDto> DetailAsync(Policy policy, PolicyActor actor, CancellationToken cancellationToken);

    /// <summary>A page of policies.</summary>
    Task<IReadOnlyList<PolicyListItemDto>> ListAsync(IReadOnlyList<Policy> policies, PolicyActor actor, int companyId, CancellationToken cancellationToken);
}
