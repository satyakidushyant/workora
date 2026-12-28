using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Moves a scheduled round to another time, place or interviewer.</summary>
public record RescheduleInterviewCommand(Guid Id, Guid InterviewerEmployeeId, DateTimeOffset ScheduledAt, string LocationOrLink)
    : IRequest<ApiResponse<CandidateDetailDto>>;
