using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Application.Features.FieldTracking.Common;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="GetMyAttendanceCalendarQuery"/>: reads the caller's month (records, approved leave, holidays of their branch,
/// their weekly days off through <see cref="IEmployeeDaysOff"/> as leave and payroll do, field visits) and builds it with
/// <see cref="AttendanceCalendar"/>.
/// </summary>
public class GetMyAttendanceCalendarQueryHandler : IRequestHandler<GetMyAttendanceCalendarQuery, ApiResponse<MyAttendanceCalendarDto>>
{
    private readonly IAttendanceRepository _attendance;
    private readonly ILeaveRequestRepository _leaves;
    private readonly IHolidayRepository _holidays;
    private readonly IFieldVisitRepository _visits;
    private readonly IEmployeeDaysOff _daysOff;
    private readonly IEmployeeRepository _employees;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="GetMyAttendanceCalendarQueryHandler"/> class.</summary>
    public GetMyAttendanceCalendarQueryHandler(IAttendanceRepository attendance, ILeaveRequestRepository leaves, IHolidayRepository holidays,
        IFieldVisitRepository visits, IEmployeeDaysOff daysOff, IEmployeeRepository employees, IUserRepository users, ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _attendance = attendance;
        _leaves = leaves;
        _holidays = holidays;
        _visits = visits;
        _daysOff = daysOff;
        _employees = employees;
        _users = users;
        _currentUser = currentUser;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyAttendanceCalendarDto>> Handle(GetMyAttendanceCalendarQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUser, _users, _employees, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<MyAttendanceCalendarDto>.Fail(EmployeeMessages.NoEmployeeLinkedToUser);
        }

        var first = new DateOnly(request.Year, request.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var timeZone = employee.Branch?.Timezone;

        var records = await _attendance.GetHistoryAsync(employee.Id, first, last, cancellationToken);
        var leaves = await _leaves.GetApprovedForEmployeeAsync(employee.Id, first, last, cancellationToken);
        var holidays = (await _holidays.GetHolidaysAsync(request.Year, employee.BranchId, employee.CompanyId, cancellationToken))
            .Where(h => h.Date >= first && h.Date <= last)
            .GroupBy(h => h.Date)
            .ToDictionary(g => g.Key, g => g.First().Name);
        var isDayOff = await _daysOff.ForAsync(employee.CompanyId, new[] { employee }, first, last, cancellationToken);
        var (fieldFrom, fieldTo) = FieldDay.Bounds(first, last);
        var fieldDays = (await _visits.GetVisitsAsync(employee.CompanyId, null, employee.Id, fieldFrom, fieldTo, cancellationToken))
            .Select(v => FieldDay.DateOf(v.CheckInTime))
            .ToHashSet();

        var today = AttendanceClock.Local(_clock.UtcNow, timeZone).Date;
        return ApiResponse<MyAttendanceCalendarDto>.Success(AttendanceCalendar.Build(request.Year, request.Month, today, employee.HireDate,
            employee.TerminationDate, records, leaves.Select(l => (l.StartDate, l.EndDate, l.LeaveType?.Name ?? string.Empty)), holidays,
            day => isDayOff(employee.Id, day), fieldDays, timeZone));
    }
}
