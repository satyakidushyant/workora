namespace Workora.Application.Features.Tasks.Common;

/// <summary>Works out the signed-in <see cref="TaskActor"/>.</summary>
public interface ITaskActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<TaskActor> ResolveAsync(CancellationToken cancellationToken);
}
