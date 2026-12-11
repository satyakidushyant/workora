using MediatR;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Queries;

/// <summary>
/// A year's holidays of the active company. Without a branch, people who manage the calendar get every holiday and everyone else
/// gets those that apply to them (company-wide and their branch's).
/// </summary>
public record GetHolidaysQuery(int Year, Guid? BranchId = null) : IRequest<ApiResponse<HolidayCalendarDto>>;
