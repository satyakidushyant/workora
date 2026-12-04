namespace Workora.Application.Features.Policies.Common;

/// <summary>Works out the signed-in <see cref="PolicyActor"/>.</summary>
public interface IPolicyActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<PolicyActor> ResolveAsync(CancellationToken cancellationToken);
}
