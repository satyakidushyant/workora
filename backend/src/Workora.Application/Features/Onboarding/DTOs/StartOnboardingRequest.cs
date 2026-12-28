namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>Body for starting an employee's onboarding (the joining date defaults to the hire date).</summary>
public record StartOnboardingRequest(Guid EmployeeId, DateOnly? StartDate);
