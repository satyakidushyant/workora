using FluentAssertions;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.Attendance;

/// <summary>An employee's own attendance month: what each day shows, and the totals.</summary>
public class AttendanceCalendarTests
{
    private const string Kolkata = "Asia/Kolkata";
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);
    private static readonly DateOnly Today = new(2026, 12, 15);
    private static readonly DateOnly Hired = new(2026, 12, 2);

    private static DateOnly Dec(int day) => new(2026, 12, day);

    private static AttendanceRecord Record(int day, AttendanceStatus status, int inHour = 9, int inMinute = 46, int? outHour = 18, int late = 0)
    {
        var record = AttendanceRecord.Create(1, Dec(day));
        DateTimeOffset? checkOut = outHour is int h ? new DateTimeOffset(2026, 12, day, h, 55, 0, Ist) : null;
        record.ApplyCorrection(new DateTimeOffset(2026, 12, day, inHour, inMinute, 0, Ist), checkOut, status, 8m);
        record.SetTiming(late, 0);
        return record;
    }

    private static MyAttendanceCalendarDto Build(IEnumerable<AttendanceRecord>? records = null,
        IEnumerable<(DateOnly Start, DateOnly End, string TypeName)>? leaves = null, Dictionary<DateOnly, string>? holidays = null,
        ISet<DateOnly>? fieldDays = null, DateOnly? lastDay = null) =>
        AttendanceCalendar.Build(2026, 12, Today, Hired, lastDay, records ?? Array.Empty<AttendanceRecord>(),
            leaves ?? Array.Empty<(DateOnly, DateOnly, string)>(), holidays ?? new Dictionary<DateOnly, string>(),
            d => d.DayOfWeek == DayOfWeek.Sunday, new HashSet<DateOnly>(fieldDays ?? new HashSet<DateOnly>()), Kolkata);

    private static string StatusOn(MyAttendanceCalendarDto c, int day) => c.Days.Single(d => d.Date == Dec(day)).Status;

    [Fact]
    public void There_is_one_entry_per_day_of_the_month()
    {
        var c = Build();

        c.Days.Should().HaveCount(31);
        c.Days.Select(d => d.Date).Should().BeInAscendingOrder();
        (c.Year, c.Month).Should().Be((2026, 12));
        c.Days.Single(d => d.IsToday).Date.Should().Be(Today);
        c.Days.Where(d => d.IsFuture).Should().HaveCount(16);
    }

    [Fact]
    public void A_record_wins_over_leave_holiday_and_day_off_and_shows_local_times()
    {
        var c = Build(
            records: new[] { Record(3, AttendanceStatus.Late, late: 16), Record(4, AttendanceStatus.HalfDay), Record(6, AttendanceStatus.Present) },
            leaves: new[] { (Dec(3), Dec(4), "Casual Leave") },
            holidays: new Dictionary<DateOnly, string> { [Dec(4)] = "Founders' Day" });

        var day3 = c.Days.Single(d => d.Date == Dec(3));
        (day3.Status, day3.CheckIn, day3.CheckOut, day3.IsLate, day3.WorkedMinutes, day3.LeaveTypeName).Should()
            .Be(("present", "09:46", "18:55", true, 549, "Casual Leave"));
        StatusOn(c, 4).Should().Be("halfDay");
        c.Days.Single(d => d.Date == Dec(4)).HolidayName.Should().Be("Founders' Day");
        StatusOn(c, 6).Should().Be("present"); // a Sunday, worked
    }

    [Fact]
    public void Without_a_record_leave_then_holiday_then_weekly_off_then_field_then_absent()
    {
        var c = Build(
            leaves: new[] { (Dec(7), Dec(8), "Sick Leave") },
            holidays: new Dictionary<DateOnly, string> { [Dec(8)] = "Holiday A", [Dec(9)] = "Holiday B", [Dec(13)] = "Sunday holiday" },
            fieldDays: new HashSet<DateOnly> { Dec(10), Dec(20), Dec(14) });

        StatusOn(c, 7).Should().Be("leave");
        StatusOn(c, 8).Should().Be("leave");
        StatusOn(c, 9).Should().Be("holiday");
        StatusOn(c, 13).Should().Be("holiday"); // holiday on a Sunday
        StatusOn(c, 6).Should().Be("weeklyOff");
        StatusOn(c, 10).Should().Be("field");
        StatusOn(c, 11).Should().Be("absent");
        StatusOn(c, 14).Should().Be("field");
    }

    [Fact]
    public void Today_and_later_show_nothing_unless_planned_and_before_joining_is_nothing()
    {
        var c = Build(
            leaves: new[] { (Dec(22), Dec(23), "Earned Leave") },
            holidays: new Dictionary<DateOnly, string> { [Dec(25)] = "Christmas" },
            fieldDays: new HashSet<DateOnly> { Dec(1) });

        StatusOn(c, 15).Should().Be("none"); // today, not yet checked in
        StatusOn(c, 16).Should().Be("none");
        StatusOn(c, 22).Should().Be("leave");
        StatusOn(c, 25).Should().Be("holiday");
        StatusOn(c, 27).Should().Be("weeklyOff");
        StatusOn(c, 1).Should().Be("none"); // before joining, even with a visit
    }

    [Fact]
    public void After_the_last_day_employed_shows_nothing()
    {
        var c = Build(lastDay: Dec(9));

        StatusOn(c, 9).Should().Be("absent");
        StatusOn(c, 10).Should().Be("none");
        StatusOn(c, 13).Should().Be("none");
    }

    [Fact]
    public void Totals_count_days_by_status_and_late_among_present()
    {
        var c = Build(
            records: new[]
            {
                Record(2, AttendanceStatus.Present), Record(3, AttendanceStatus.Late), Record(4, AttendanceStatus.Present, late: 5),
                Record(5, AttendanceStatus.HalfDay), Record(9, AttendanceStatus.Absent, outHour: null)
            },
            leaves: new[] { (Dec(7), Dec(7), "Sick Leave") },
            holidays: new Dictionary<DateOnly, string> { [Dec(8)] = "Holiday" },
            fieldDays: new HashSet<DateOnly> { Dec(10) });

        // 2-14 Dec: present 2,3,4; half day 5; leave 7; holiday 8; absent 9 (marked), 11, 12, 14; field 10. Sundays 6, 13, 20, 27 are off.
        c.Totals.Should().Be(new AttendanceCalendarTotalsDto(Present: 3, Late: 2, HalfDay: 1, Absent: 4, Leave: 1, Field: 1, Holiday: 1, WeeklyOff: 4));
        c.Days.Single(d => d.Date == Dec(9)).Should().Match<AttendanceCalendarDayDto>(d => d.CheckOut == null && d.WorkedMinutes == null && !d.IsLate);
    }

    [Theory]
    [InlineData(AttendanceStatus.Present, AttendanceDayStatus.Present)]
    [InlineData(AttendanceStatus.Late, AttendanceDayStatus.Present)]
    [InlineData(AttendanceStatus.HalfDay, AttendanceDayStatus.HalfDay)]
    [InlineData(AttendanceStatus.Absent, AttendanceDayStatus.Absent)]
    [InlineData(AttendanceStatus.OnLeave, AttendanceDayStatus.Leave)]
    [InlineData(AttendanceStatus.Holiday, AttendanceDayStatus.Holiday)]
    [InlineData(AttendanceStatus.Weekend, AttendanceDayStatus.WeeklyOff)]
    public void A_record_status_maps_to_a_day_status(AttendanceStatus record, AttendanceDayStatus day)
    {
        AttendanceCalendar.FromRecord(record).Should().Be(day);
    }
}
