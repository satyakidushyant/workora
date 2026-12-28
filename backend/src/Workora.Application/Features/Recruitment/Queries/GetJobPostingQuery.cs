using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>A job posting with all its candidates.</summary>
public record GetJobPostingQuery(Guid Id) : IRequest<ApiResponse<JobDetailDto>>;
