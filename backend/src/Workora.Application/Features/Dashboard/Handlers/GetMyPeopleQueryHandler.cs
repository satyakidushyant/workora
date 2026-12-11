using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Announcements.DTOs;
using Workora.Application.Features.Dashboard.Common;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Handlers;

/// <summary>
/// Handler for <see cref="GetMyPeopleQuery"/> (FR-AC.11). Everything is of the active company's active employees. Without an employee
/// record of that company the caller still gets birthdays, anniversaries and who is out (company-wide), company-wide holidays and
/// announcements, and no own leave.
/// </summary>
public class GetMyPeopleQueryHandler : IRequestHandler<GetMyPeopleQuery, ApiResponse<MyPeopleDto>>
{
    private readonly IMyPeopleReader _people;
    private readonly IAnnouncementRepository _announcements;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="GetMyPeopleQueryHandler"/> class.</summary>
    public GetMyPeopleQueryHandler(IMyPeopleReader people, IAnnouncementRepository announcements, ISelfServiceEmployeeResolver self, ITenantContext tenant,
        IDateTimeProvider clock)
    {
        _people = people;
        _announcements = announcements;
        _self = self;
        _tenant = tenant;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyPeopleDto>> Handle(GetMyPeopleQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.ResolveCompanyId() is not int companyId || companyId <= 0) return ApiResponse<MyPeopleDto>.Fail(DashboardMessages.NoCompany);

        var (found, _) = await _self.ResolveAsync(cancellationToken);
        var employee = found != null && found.CompanyId == companyId ? found : null;
        var branchId = employee?.BranchId;
        var today = DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

        var dates = await _people.PeopleDatesAsync(companyId, PeopleDates.MonthsOf(today, DashboardLimits.PeopleWindowDays), cancellationToken);
        var (fieldFrom, fieldTo) = FieldDay.Bounds(today);
        var outToday = await _people.OutTodayAsync(companyId, branchId, employee?.Id, today, fieldFrom, fieldTo, DashboardLimits.MaxOutToday, cancellationToken);
        var holidays = await _people.UpcomingHolidaysAsync(companyId, branchId, today, DashboardLimits.MaxHolidays, cancellationToken);
        var leaves = employee == null
            ? new List<RecentLeaveRow>()
            : await _people.RecentLeavesAsync(employee.Id, DashboardLimits.MaxRecentLeaves, cancellationToken);
        var announcements = await _announcements.GetCurrentAsync(companyId, today, branchId, AnnouncementLimits.MaxCurrent, cancellationToken);

        return ApiResponse<MyPeopleDto>.Success(new MyPeopleDto(
            PeopleDates.Birthdays(dates, today, DashboardLimits.PeopleWindowDays, DashboardLimits.MaxBirthdays),
            PeopleDates.Anniversaries(dates, today, DashboardLimits.PeopleWindowDays, DashboardLimits.MaxAnniversaries),
            holidays.Select(UpcomingHolidayDto.From).ToList(),
            outToday.Select(OutTodayDto.From).ToList(),
            leaves.Select(RecentLeaveDto.From).ToList(),
            announcements.Select(a => AnnouncementDto.From(a, today)).ToList()));
    }
}
