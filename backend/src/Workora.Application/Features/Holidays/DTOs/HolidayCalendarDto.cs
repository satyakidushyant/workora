namespace Workora.Application.Features.Holidays.DTOs;

/// <summary>
/// A year's holidays with the weekly days off. <see cref="BranchId"/> is the branch shown (company-wide holidays and that branch's),
/// or none for every holiday of the company.
/// </summary>
public record HolidayCalendarDto(int Year, Guid? BranchId, IReadOnlyList<HolidayDto> Holidays, WeeklyOffDto WeeklyOff, bool CanManage);
