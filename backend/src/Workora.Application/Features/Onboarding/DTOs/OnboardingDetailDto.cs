using Workora.Application.Features.Onboarding.Common;

namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>An onboarding with its items, in order.</summary>
public record OnboardingDetailDto(OnboardingDto Onboarding, IReadOnlyList<OnboardingItemDto> Items, OnboardingActionsDto Actions, bool IsSelf)
{
    /// <summary>Maps an onboarding for the caller.</summary>
    public static OnboardingDetailDto From(Domain.Entities.Onboarding o, OnboardingActor actor, DateOnly today) =>
        new(OnboardingDto.From(o, today),
            o.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => OnboardingItemDto.From(o, i, actor, today)).ToList(),
            actor.Actions(o), actor.IsSelf(o));
}
