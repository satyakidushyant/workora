namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>What the caller may do with an onboarding item.</summary>
public record OnboardingItemActionsDto(bool Upload, bool Complete, bool SendBack, bool Waive, bool Reopen, bool Download);
