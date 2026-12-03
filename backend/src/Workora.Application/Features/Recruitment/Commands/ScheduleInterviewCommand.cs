using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Schedules the next interview round of a candidate.</summary>
public record ScheduleInterviewCommand(int CandidateId, int InterviewerEmployeeId, DateTimeOffset ScheduledAt, string LocationOrLink)
    : IRequest<ApiResponse<CandidateDetailDto>>;
