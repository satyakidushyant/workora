namespace Workora.Application.Features.Documents.Common;

/// <summary>Works out the signed-in <see cref="DocumentActor"/>.</summary>
public interface IDocumentActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<DocumentActor> ResolveAsync(CancellationToken cancellationToken);
}
