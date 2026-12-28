namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Body to schedule or reschedule a round.</summary>
public record InterviewRequest(Guid InterviewerEmployeeId, DateTimeOffset ScheduledAt, string LocationOrLink);
