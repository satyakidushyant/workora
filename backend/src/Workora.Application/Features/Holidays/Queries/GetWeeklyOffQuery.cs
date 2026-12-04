using MediatR;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Queries;

/// <summary>The active company's weekly days off.</summary>
public record GetWeeklyOffQuery : IRequest<ApiResponse<WeeklyOffDto>>;
