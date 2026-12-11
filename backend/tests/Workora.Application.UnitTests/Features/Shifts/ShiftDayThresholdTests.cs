using FluentAssertions;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.Shifts;

public class ShiftDayThresholdTests
{
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    private static Shift DayShift(decimal? half, decimal? full) =>
        Shift.Create(1, "General", "GEN", new TimeOnly(9, 0), new TimeOnly(18, 0), false, 15, 60, null, null, half, full);

    private static AttendanceRecord Worked(int inHour, int outHour, int outMinute = 0, AttendanceStatus status = AttendanceStatus.Present)
    {
        var record = AttendanceRecord.Create(1, new DateOnly(2026, 12, 1));
        record.CheckIn(new DateTimeOffset(2026, 12, 1, inHour, 0, 0, Ist), status);
        record.CheckOut(new DateTimeOffset(2026, 12, 1, outHour, outMinute, 0, Ist), 8m);
        return record;
    }

    [Theory]
    [InlineData(9, 18, null)]
    [InlineData(9, 16, AttendanceStatus.HalfDay)]
    [InlineData(9, 13, AttendanceStatus.HalfDay)]
    [InlineData(9, 12, AttendanceStatus.Absent)]
    public void Short_days_become_half_days_or_absent(int inHour, int outHour, AttendanceStatus? expected)
    {
        var record = Worked(inHour, outHour);

        var result = record.ApplyDayThresholds(DayShift(4m, 8m));

        result.Should().Be(expected);
        record.Status.Should().Be(expected ?? AttendanceStatus.Present);
    }

    [Fact]
    public void A_late_full_day_stays_late()
    {
        var record = Worked(10, 18, 30, AttendanceStatus.Late);

        record.ApplyDayThresholds(DayShift(4m, 8m)).Should().BeNull();
        record.Status.Should().Be(AttendanceStatus.Late);
    }

    [Fact]
    public void A_late_short_day_becomes_a_half_day()
    {
        var record = Worked(11, 17, 0, AttendanceStatus.Late);

        record.ApplyDayThresholds(DayShift(4m, 8m)).Should().Be(AttendanceStatus.HalfDay);
    }

    [Fact]
    public void Without_thresholds_or_a_shift_the_day_stands()
    {
        Worked(9, 10).ApplyDayThresholds(DayShift(null, null)).Should().BeNull();
        Worked(9, 10).ApplyDayThresholds(null).Should().BeNull();
    }

    [Fact]
    public void Only_a_full_day_threshold_never_marks_absent()
    {
        Worked(9, 10).ApplyDayThresholds(DayShift(null, 8m)).Should().Be(AttendanceStatus.HalfDay);
    }

    [Fact]
    public void A_day_without_a_check_out_is_left_alone()
    {
        var record = AttendanceRecord.Create(1, new DateOnly(2026, 12, 1));
        record.CheckIn(new DateTimeOffset(2026, 12, 1, 9, 0, 0, Ist));

        record.ApplyDayThresholds(DayShift(4m, 8m)).Should().BeNull();
        record.Status.Should().Be(AttendanceStatus.Present);
    }

    [Fact]
    public void Updating_a_shift_sets_and_clears_the_thresholds()
    {
        var shift = DayShift(4m, 8m);
        shift.Update("General", "GEN", new TimeOnly(9, 0), new TimeOnly(18, 0), false, 15, 60, null, null, null, 7.5m);

        shift.HalfDayHours.Should().BeNull();
        shift.FullDayHours.Should().Be(7.5m);
    }

    [Theory]
    [InlineData(0.0, null, "HalfDayHours")]
    [InlineData(9.0, null, "HalfDayHours")]
    [InlineData(null, 9.5, "FullDayHours")]
    [InlineData(null, -1.0, "FullDayHours")]
    [InlineData(6.0, 5.0, "HalfDayHours")]
    [InlineData(5.0, 5.0, "HalfDayHours")]
    public async Task Validator_rejects_thresholds_outside_the_shift(double? half, double? full, string field)
    {
        var cmd = new CreateShiftCommand(FakeEntityIdResolver.Uuid(1), "General", "GEN", new TimeOnly(9, 0), new TimeOnly(18, 0), false, 15, 60, null, null,
            (decimal?)half, (decimal?)full);

        (await new CreateShiftCommandValidator(new FakeEntityIdResolver()).ValidateAsync(cmd)).Errors.Should().Contain(e => e.PropertyName == field);
    }

    [Fact]
    public void Validator_accepts_thresholds_within_a_night_shift()
    {
        var cmd = new UpdateShiftCommand(FakeEntityIdResolver.Uuid(3), "Night", "N", new TimeOnly(22, 0), new TimeOnly(6, 0), true, 15, 30, null, null, 4m, 8m);

        new UpdateShiftCommandValidator().Validate(cmd).IsValid.Should().BeTrue();
    }
}
