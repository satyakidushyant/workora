namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>What the caller may do with an onboarding.</summary>
public record OnboardingActionsDto(bool Cancel, bool AddItem);
