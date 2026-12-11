using MediatR;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Queries;

/// <summary>One holiday of the active company.</summary>
public record GetHolidayQuery(Guid Id) : IRequest<ApiResponse<HolidayDto>>;
