namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>A page of onboardings and the headline numbers.</summary>
public record OnboardingPageDto(IReadOnlyList<OnboardingDto> Items, int TotalCount, int PageNumber, int PageSize, OnboardingCountsDto Counts);
