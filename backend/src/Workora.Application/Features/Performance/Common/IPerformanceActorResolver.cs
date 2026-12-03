namespace Workora.Application.Features.Performance.Common;

/// <summary>Works out the signed-in <see cref="PerformanceActor"/>.</summary>
public interface IPerformanceActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<PerformanceActor> ResolveAsync(CancellationToken cancellationToken);
}
