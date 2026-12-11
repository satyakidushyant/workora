using FluentAssertions;
using Workora.Application.Features.Shifts.Common;

namespace Workora.Application.UnitTests.Features.ShiftRosters;

public class RosterCycleTests
{
    private const int Day = 1;
    private const int Night = 2;
    private static readonly DateOnly Start = new(2026, 12, 1);

    // Two days, two nights, two off.
    private static readonly int?[] SixDay = { Day, Day, Night, Night, null, null };

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 5, 5)]
    [InlineData(0, 6, 0)]
    [InlineData(4, 1, 5)]
    [InlineData(4, 2, 0)]
    [InlineData(2, 13, 3)]
    public void Day_index_moves_one_day_on_and_wraps_round(int startDayIndex, int daysLater, int expected) =>
        RosterCycle.DayIndexOn(Start, startDayIndex, 6, Start.AddDays(daysLater)).Should().Be(expected);

    [Fact]
    public void Day_index_before_the_start_is_refused()
    {
        var act = () => RosterCycle.DayIndexOn(Start, 0, 6, Start.AddDays(-1));
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Shift_on_a_day_is_null_on_an_off_day()
    {
        RosterCycle.ShiftOn(SixDay, Start, 0, Start).Should().Be(Day);
        RosterCycle.ShiftOn(SixDay, Start, 0, Start.AddDays(2)).Should().Be(Night);
        RosterCycle.ShiftOn(SixDay, Start, 0, Start.AddDays(4)).Should().BeNull();
        RosterCycle.ShiftOn(SixDay, Start, 3, Start).Should().Be(Night);
    }

    [Fact]
    public void Runs_merge_consecutive_days_and_skip_days_off()
    {
        var runs = RosterCycle.Runs(SixDay, Start, 0, Start, Start.AddDays(11));

        runs.Should().Equal(
            new RosterRun(Day, Start, Start.AddDays(1)),
            new RosterRun(Night, Start.AddDays(2), Start.AddDays(3)),
            new RosterRun(Day, Start.AddDays(6), Start.AddDays(7)),
            new RosterRun(Night, Start.AddDays(8), Start.AddDays(9)));
    }

    [Fact]
    public void Runs_wrap_round_from_a_later_start_day_and_cut_at_the_end()
    {
        // Starts on the second night: night, off, off, day, day, night (cut).
        var runs = RosterCycle.Runs(SixDay, Start, 3, Start, Start.AddDays(5));

        runs.Should().Equal(
            new RosterRun(Night, Start, Start),
            new RosterRun(Day, Start.AddDays(3), Start.AddDays(4)),
            new RosterRun(Night, Start.AddDays(5), Start.AddDays(5)));
    }

    [Fact]
    public void A_run_carries_over_the_end_of_the_cycle_when_the_shift_is_the_same()
    {
        int?[] days = { Day, null, Day };

        var runs = RosterCycle.Runs(days, Start, 0, Start, Start.AddDays(3));

        runs.Should().Equal(new RosterRun(Day, Start, Start), new RosterRun(Day, Start.AddDays(2), Start.AddDays(3)));
    }

    [Fact]
    public void Runs_skip_days_before_the_start_and_an_empty_range()
    {
        RosterCycle.Runs(SixDay, Start, 0, Start.AddDays(-3), Start).Should().Equal(new RosterRun(Day, Start, Start));
        RosterCycle.Runs(SixDay, Start, 0, Start.AddDays(4), Start.AddDays(5)).Should().BeEmpty();
        RosterCycle.Runs(SixDay, Start, 0, Start.AddDays(2), Start.AddDays(1)).Should().BeEmpty();
    }
}
