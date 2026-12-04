namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>The headline numbers of the onboarding list.</summary>
public record OnboardingCountsDto(int InProgress, int Overdue, int DocumentsToCheck, int CompletedThisMonth);
