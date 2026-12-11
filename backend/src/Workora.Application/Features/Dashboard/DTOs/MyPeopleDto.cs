using Workora.Application.Features.Announcements.DTOs;

namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>The employee dashboard's people widgets (FR-AC.11).</summary>
/// <param name="Birthdays">Colleagues' birthdays in the next 30 days, the nearest first.</param>
/// <param name="Anniversaries">Colleagues' work anniversaries in the next 30 days, the nearest first.</param>
/// <param name="Holidays">The next holidays of the caller's branch and the whole company.</param>
/// <param name="OutToday">Colleagues on leave or on a field visit today.</param>
/// <param name="RecentLeaves">The caller's own latest leave requests.</param>
/// <param name="Announcements">The announcements current for the caller.</param>
public sealed record MyPeopleDto(
    List<BirthdayDto> Birthdays,
    List<AnniversaryDto> Anniversaries,
    List<UpcomingHolidayDto> Holidays,
    List<OutTodayDto> OutToday,
    List<RecentLeaveDto> RecentLeaves,
    List<AnnouncementDto> Announcements);
