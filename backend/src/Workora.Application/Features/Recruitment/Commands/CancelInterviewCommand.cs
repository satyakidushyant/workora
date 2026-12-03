using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Cancels a scheduled round.</summary>
public record CancelInterviewCommand(int Id) : IRequest<ApiResponse<CandidateDetailDto>>;
