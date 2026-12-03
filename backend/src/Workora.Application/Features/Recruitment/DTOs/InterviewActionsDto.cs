namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>What the caller may do with an interview round.</summary>
public record InterviewActionsDto(bool Reschedule, bool Cancel, bool Feedback);
