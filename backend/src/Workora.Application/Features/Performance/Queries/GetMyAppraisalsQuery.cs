using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Queries;

/// <summary>The caller's own reviews.</summary>
public record GetMyAppraisalsQuery : IRequest<ApiResponse<IReadOnlyList<AppraisalDto>>>;
