namespace Workora.Application.Features.Onboarding.Common;

/// <summary>Works out the signed-in <see cref="OnboardingActor"/>.</summary>
public interface IOnboardingActorResolver
{
    /// <summary>The signed-in user.</summary>
    Task<OnboardingActor> ResolveAsync(CancellationToken cancellationToken);
}
