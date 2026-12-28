using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>A candidate with rounds, offers and timeline (as much as the caller may see).</summary>
public record GetCandidateQuery(Guid Id) : IRequest<ApiResponse<CandidateDetailDto>>;
