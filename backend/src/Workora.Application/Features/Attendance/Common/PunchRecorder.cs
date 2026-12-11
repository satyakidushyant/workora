using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// What a check-in or check-out by the employee does to their day, shared by web check-in and check-out and QR scans (FR-17.1,
/// FR-17.6): the status (late against the shift and grace period), worked and overtime hours, the half-day and full-day thresholds,
/// late and early-exit minutes on the branch clock, and how and where the punch was made.
/// </summary>
public static class PunchRecorder
{
    private const decimal DefaultExpectedHours = 8.0m;

    /// <summary>The status of a check-in at <paramref name="localTime"/> on the branch clock: late after the shift start plus grace.</summary>
    /// <param name="localTime">The check-in time on the branch clock.</param>
    /// <param name="shift">The day's shift, if any.</param>
    /// <returns>Present or Late.</returns>
    public static AttendanceStatus CheckInStatus(TimeOnly localTime, Shift? shift) =>
        shift != null && AttendanceClock.IsLate(localTime, shift.StartTime, shift.GracePeriodMinutes) ? AttendanceStatus.Late : AttendanceStatus.Present;

    /// <summary>Whether a record is a night shift checked into and not yet out, which is checked out the next morning.</summary>
    /// <param name="record">The previous day's record.</param>
    /// <returns>True when the next punch should check it out.</returns>
    public static bool IsOpenNightShift([NotNullWhen(true)] AttendanceRecord? record) =>
        record is { CheckInTime: not null, CheckOutTime: null } && record.Shift?.SpansMidnight == true;

    /// <summary>
    /// Checks in on <paramref name="existing"/> (a day without a check-in yet) or on a new record, which the caller adds.
    /// </summary>
    /// <param name="employeeId">The employee.</param>
    /// <param name="existing">The day's record, if there is one.</param>
    /// <param name="day">The day on the branch clock.</param>
    /// <param name="now">The time of the check-in.</param>
    /// <param name="status">From <see cref="CheckInStatus"/>.</param>
    /// <param name="assignment">The day's shift assignment, if any.</param>
    /// <param name="capture">How and where the check-in was made.</param>
    /// <param name="remarks">Remarks for a new record.</param>
    /// <param name="timeZoneId">The branch's time zone.</param>
    /// <returns>The record checked into.</returns>
    public static AttendanceRecord CheckIn(int employeeId, AttendanceRecord? existing, DateOnly day, DateTimeOffset now, AttendanceStatus status,
        EmployeeShiftAssignment? assignment, PunchCapture capture, string? remarks, string? timeZoneId)
    {
        AttendanceRecord record;
        if (existing != null)
        {
            existing.CheckIn(now, status);
            record = existing;
        }
        else
        {
            record = AttendanceRecord.Create(employeeId, day, now, null, status, 0, 0, assignment?.ShiftId, remarks);
        }

        record.CaptureCheckIn(capture);
        var (lateMinutes, earlyMinutes) = ShiftTiming.For(day, record.CheckInTime, record.CheckOutTime, assignment?.Shift, timeZoneId);
        record.SetTiming(lateMinutes, earlyMinutes);
        return record;
    }

    /// <summary>Checks out: worked and overtime hours, the day thresholds, late and early-exit minutes, and how it was made.</summary>
    /// <param name="record">The record checked into.</param>
    /// <param name="now">The time of the check-out.</param>
    /// <param name="capture">How and where the check-out was made.</param>
    /// <param name="timeZoneId">The branch's time zone.</param>
    /// <returns>Half day or absent when too few hours were worked, else null.</returns>
    public static AttendanceStatus? CheckOut(AttendanceRecord record, DateTimeOffset now, PunchCapture capture, string? timeZoneId)
    {
        record.CheckOut(now, record.Shift?.ExpectedWorkHours ?? DefaultExpectedHours);
        record.CaptureCheckOut(capture);
        var shortDay = record.ApplyDayThresholds(record.Shift);
        var (lateMinutes, earlyMinutes) = ShiftTiming.For(record.AttendanceDate, record.CheckInTime, record.CheckOutTime, record.Shift, timeZoneId);
        record.SetTiming(lateMinutes, earlyMinutes);
        return shortDay;
    }

    /// <summary>What to tell the employee after a check-out: a short day says how many hours were worked and needed.</summary>
    /// <param name="record">The record checked out.</param>
    /// <param name="shortDay">From <see cref="CheckOut"/>.</param>
    /// <returns>The message.</returns>
    public static string CheckOutMessage(AttendanceRecord record, AttendanceStatus? shortDay) => shortDay switch
    {
        AttendanceStatus.HalfDay => string.Format(CultureInfo.InvariantCulture, AttendanceMessages.CheckedOutHalfDayFormat,
            Hours(record.WorkingHours), Hours(record.Shift!.FullDayHours!.Value)),
        AttendanceStatus.Absent => string.Format(CultureInfo.InvariantCulture, AttendanceMessages.CheckedOutAbsentFormat,
            Hours(record.WorkingHours), Hours(record.Shift!.HalfDayHours!.Value)),
        _ => AttendanceMessages.CheckedOut
    };

    private static string Hours(decimal hours) => hours.ToString("0.##", CultureInfo.InvariantCulture);
}
