namespace Workora.Application.Features.Training.Common;

/// <summary>Works out the signed-in <see cref="TrainingActor"/>.</summary>
public interface ITrainingActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<TrainingActor> ResolveAsync(CancellationToken cancellationToken);
}
