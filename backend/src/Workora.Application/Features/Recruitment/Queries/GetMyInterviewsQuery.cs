using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>Interview rounds given to the caller: scheduled first, then the ones they have done.</summary>
public record GetMyInterviewsQuery : IRequest<ApiResponse<IReadOnlyList<MyInterviewDto>>>;
