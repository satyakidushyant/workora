using FluentAssertions;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Validators;

namespace Workora.Application.UnitTests.Features.Attendance;

public class AttendanceClockTests
{
    [Fact]
    public void Uses_the_branch_time_zone_for_date_and_time()
    {
        // 20:00 UTC on 2 Dec is 01:30 on 3 Dec in India.
        var (date, time) = AttendanceClock.Local(new DateTimeOffset(2026, 12, 2, 20, 0, 0, TimeSpan.Zero), "Asia/Kolkata");
        date.Should().Be(new DateOnly(2026, 12, 3));
        time.Should().Be(new TimeOnly(1, 30));
    }

    [Fact]
    public void Unknown_or_missing_zone_means_utc()
    {
        var now = new DateTimeOffset(2026, 12, 2, 20, 0, 0, TimeSpan.Zero);
        AttendanceClock.Local(now, "Not/AZone").Should().Be((new DateOnly(2026, 12, 2), new TimeOnly(20, 0)));
        AttendanceClock.Local(now, null).Should().Be((new DateOnly(2026, 12, 2), new TimeOnly(20, 0)));
    }

    [Theory]
    [InlineData("09:10", "09:00", 15, false)] // within grace
    [InlineData("09:16", "09:00", 15, true)]
    [InlineData("08:40", "09:00", 15, false)] // early
    [InlineData("21:50", "22:00", 10, false)] // early for a night shift
    [InlineData("22:30", "22:00", 10, true)]
    [InlineData("00:30", "22:00", 10, true)]  // after midnight, still late for a night shift
    public void Late_means_after_start_plus_grace(string checkIn, string start, int grace, bool late)
    {
        AttendanceClock.IsLate(TimeOnly.Parse(checkIn), TimeOnly.Parse(start), grace).Should().Be(late);
    }

    [Fact]
    public void Profile_phone_is_checked()
    {
        var validator = new UpdateMyEmployeeProfileCommandValidator();
        validator.Validate(new UpdateMyEmployeeProfileCommand("+91 98765 43210", "Pune")).IsValid.Should().BeTrue();
        validator.Validate(new UpdateMyEmployeeProfileCommand("call me", null)).IsValid.Should().BeFalse();
        validator.Validate(new UpdateMyEmployeeProfileCommand(null, null)).IsValid.Should().BeTrue();
    }
}
