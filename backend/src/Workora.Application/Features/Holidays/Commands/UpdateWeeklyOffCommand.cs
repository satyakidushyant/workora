using MediatR;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Commands;

/// <summary>Sets the active company's weekly days off; leave counts them from then on.</summary>
public record UpdateWeeklyOffCommand(IReadOnlyList<DayOfWeek> Days, bool AlternateSaturdays) : IRequest<ApiResponse<WeeklyOffDto>>;
