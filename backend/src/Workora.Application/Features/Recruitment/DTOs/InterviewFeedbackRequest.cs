using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Body of the interviewer's feedback.</summary>
public record InterviewFeedbackRequest(InterviewResult Result, int Rating, string Feedback);
