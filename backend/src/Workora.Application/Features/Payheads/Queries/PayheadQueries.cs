using MediatR;
using Workora.Application.Features.Payheads.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payheads.Queries;

/// <summary>The active company's payheads, in use or not.</summary>
public sealed record GetPayheadsQuery : IRequest<ApiResponse<PayheadListDto>>;
