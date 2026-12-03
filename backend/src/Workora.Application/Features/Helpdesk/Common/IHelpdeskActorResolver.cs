namespace Workora.Application.Features.Helpdesk.Common;

/// <summary>Works out the signed-in <see cref="HelpdeskActor"/>.</summary>
public interface IHelpdeskActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<HelpdeskActor> ResolveAsync(CancellationToken cancellationToken);
}
