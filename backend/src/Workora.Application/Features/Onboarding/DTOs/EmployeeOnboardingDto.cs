namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>An employee's onboarding (null when none was started) and whether the caller may start one.</summary>
public record EmployeeOnboardingDto(OnboardingDetailDto? Onboarding, bool CanStart);
