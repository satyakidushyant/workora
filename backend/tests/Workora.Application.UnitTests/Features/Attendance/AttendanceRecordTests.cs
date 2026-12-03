using FluentAssertions;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Xunit;

namespace Workora.Application.UnitTests.Features.Attendance;

public class AttendanceRecordTests
{
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    [Fact]
    public void Times_are_stored_in_utc_and_hours_computed()
    {
        var record = AttendanceRecord.Create(1, new DateOnly(2026, 12, 1));
        record.ApplyCorrection(
            new DateTimeOffset(2026, 12, 1, 9, 5, 0, Ist),
            new DateTimeOffset(2026, 12, 1, 18, 30, 0, Ist),
            AttendanceStatus.Present,
            8m);

        record.CheckInTime!.Value.Offset.Should().Be(TimeSpan.Zero);
        record.CheckInTime.Value.Should().Be(new DateTimeOffset(2026, 12, 1, 3, 35, 0, TimeSpan.Zero));
        record.WorkingHours.Should().Be(9.42m);
        record.OvertimeHours.Should().Be(1.42m);
    }

    [Fact]
    public void Clearing_the_times_clears_the_hours()
    {
        var record = AttendanceRecord.Create(1, new DateOnly(2026, 12, 1));
        record.ApplyCorrection(new DateTimeOffset(2026, 12, 1, 9, 0, 0, Ist), new DateTimeOffset(2026, 12, 1, 19, 0, 0, Ist), AttendanceStatus.Present, 8m);
        record.ApplyCorrection(null, null, AttendanceStatus.Absent);

        record.WorkingHours.Should().Be(0);
        record.OvertimeHours.Should().Be(0);
        record.Status.Should().Be(AttendanceStatus.Absent);
    }

    [Fact]
    public void Correction_request_times_are_stored_in_utc()
    {
        var correction = AttendanceCorrection.Create(1, new DateTimeOffset(2026, 12, 1, 9, 0, 0, Ist), null, "Card reader down");
        correction.RequestedCheckInTime!.Value.Offset.Should().Be(TimeSpan.Zero);
    }
}
