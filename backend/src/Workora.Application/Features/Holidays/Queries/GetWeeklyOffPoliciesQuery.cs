using MediatR;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Queries;

/// <summary>
/// Gets the active company's weekly days off and its weekly-off policies with their branches.
/// </summary>
public record GetWeeklyOffPoliciesQuery : IRequest<ApiResponse<WeeklyOffPoliciesDto>>;
