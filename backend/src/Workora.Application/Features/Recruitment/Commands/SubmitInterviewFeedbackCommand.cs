using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>The interviewer's verdict, rating and feedback on their round.</summary>
public record SubmitInterviewFeedbackCommand(Guid Id, InterviewResult Result, int Rating, string Feedback) : IRequest<ApiResponse<CandidateDetailDto>>;
