using System.Globalization;
using System.Text.Json;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Builds an employee's attendance month (pure). For each day, in order: an attendance record wins (its status; late from the record);
/// outside employment (before joining or after the last day) the day shows nothing; then approved leave, a holiday of the branch or the
/// company, the weekly day off, a field visit; a past working day with nothing is absent; today and later days show nothing.
/// </summary>
public static class AttendanceCalendar
{
    /// <summary>Builds the month.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="today">Today on the branch's clock.</param>
    /// <param name="hireDate">The joining date.</param>
    /// <param name="lastDay">The last day employed, if the employee has left.</param>
    /// <param name="records">The month's attendance records.</param>
    /// <param name="leaves">Approved leave overlapping the month: first day, last day and leave type name.</param>
    /// <param name="holidays">Holidays of the branch and the whole company, by day.</param>
    /// <param name="isWeeklyOff">Whether a day is the employee's weekly day off.</param>
    /// <param name="fieldDays">Days with a field visit.</param>
    /// <param name="timeZoneId">The branch's time zone, for check-in and check-out times.</param>
    /// <returns>The calendar.</returns>
    public static MyAttendanceCalendarDto Build(int year, int month, DateOnly today, DateOnly hireDate, DateOnly? lastDay,
        IEnumerable<AttendanceRecord> records, IEnumerable<(DateOnly Start, DateOnly End, string TypeName)> leaves,
        IReadOnlyDictionary<DateOnly, string> holidays, Func<DateOnly, bool> isWeeklyOff, IReadOnlySet<DateOnly> fieldDays, string? timeZoneId)
    {
        var byDate = records.GroupBy(r => r.AttendanceDate).ToDictionary(g => g.Key, g => g.First());
        var leaveList = leaves.OrderBy(l => l.Start).ToList();
        var days = new List<AttendanceCalendarDayDto>();
        for (var date = new DateOnly(year, month, 1); date.Month == month; date = date.AddDays(1))
        {
            byDate.TryGetValue(date, out var record);
            var leave = leaveList.FirstOrDefault(l => l.Start <= date && l.End >= date);
            var holiday = holidays.TryGetValue(date, out var name) ? name : null;
            var employed = date >= hireDate && (lastDay == null || date <= lastDay);

            AttendanceDayStatus status;
            if (record != null) status = FromRecord(record.Status);
            else if (!employed) status = AttendanceDayStatus.None;
            else if (leave != default) status = AttendanceDayStatus.Leave;
            else if (holiday != null) status = AttendanceDayStatus.Holiday;
            else if (isWeeklyOff(date)) status = AttendanceDayStatus.WeeklyOff;
            else if (fieldDays.Contains(date)) status = AttendanceDayStatus.Field;
            else if (date < today) status = AttendanceDayStatus.Absent;
            else status = AttendanceDayStatus.None;

            var worked = record != null && status is AttendanceDayStatus.Present or AttendanceDayStatus.HalfDay;
            days.Add(new AttendanceCalendarDayDto(
                date,
                JsonNamingPolicy.CamelCase.ConvertName(status.ToString()),
                Time(record?.CheckInTime, timeZoneId),
                Time(record?.CheckOutTime, timeZoneId),
                record?.CheckOutTime != null ? (int)Math.Round(record.WorkingHours * 60m, MidpointRounding.AwayFromZero) : null,
                worked && (record!.Status == AttendanceStatus.Late || record.LateMinutes > 0),
                holiday,
                leave == default ? null : leave.TypeName,
                date == today,
                date > today));
        }

        return new MyAttendanceCalendarDto(year, month, Totals(days), days);
    }

    /// <summary>What a day with an attendance record shows.</summary>
    /// <param name="status">The record's status.</param>
    /// <returns>The day's status.</returns>
    public static AttendanceDayStatus FromRecord(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present or AttendanceStatus.Late => AttendanceDayStatus.Present,
        AttendanceStatus.HalfDay => AttendanceDayStatus.HalfDay,
        AttendanceStatus.Absent => AttendanceDayStatus.Absent,
        AttendanceStatus.OnLeave => AttendanceDayStatus.Leave,
        AttendanceStatus.Holiday => AttendanceDayStatus.Holiday,
        AttendanceStatus.Weekend => AttendanceDayStatus.WeeklyOff,
        _ => AttendanceDayStatus.None
    };

    private static AttendanceCalendarTotalsDto Totals(IReadOnlyCollection<AttendanceCalendarDayDto> days)
    {
        int Count(AttendanceDayStatus s)
        {
            var word = JsonNamingPolicy.CamelCase.ConvertName(s.ToString());
            return days.Count(d => d.Status == word);
        }

        var present = JsonNamingPolicy.CamelCase.ConvertName(nameof(AttendanceDayStatus.Present));
        return new AttendanceCalendarTotalsDto(
            Count(AttendanceDayStatus.Present),
            days.Count(d => d.Status == present && d.IsLate),
            Count(AttendanceDayStatus.HalfDay),
            Count(AttendanceDayStatus.Absent),
            Count(AttendanceDayStatus.Leave),
            Count(AttendanceDayStatus.Field),
            Count(AttendanceDayStatus.Holiday),
            Count(AttendanceDayStatus.WeeklyOff));
    }

    private static string? Time(DateTimeOffset? moment, string? timeZoneId) =>
        moment is { } m ? AttendanceClock.Local(m, timeZoneId).Time.ToString(AttendanceCalendarLimits.TimeFormat, CultureInfo.InvariantCulture) : null;
}
