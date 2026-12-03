using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Screens, shortlists, rejects (with a reason), withdraws or reconsiders a candidate.</summary>
public record MoveCandidateCommand(int Id, CandidateMove Move, string? Reason) : IRequest<ApiResponse<CandidateDetailDto>>;
