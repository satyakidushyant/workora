using FluentAssertions;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;

namespace Workora.Application.UnitTests.Features.Leave;

public class LeaveRulesTests
{
    private static readonly IReadOnlySet<DateOnly> NoHolidays = new HashSet<DateOnly>();
    private static readonly WeeklyOff Sunday = WeeklyOff.Default;

    [Fact]
    public void Counts_both_ends_of_the_range()
    {
        LeaveDays.Count(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 9), false, NoHolidays, Sunday).Should().Be(3m);
    }

    [Fact]
    public void Skips_holidays()
    {
        var holidays = new HashSet<DateOnly> { new(2026, 12, 25) };
        LeaveDays.Count(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), false, holidays, Sunday).Should().Be(2m);
    }

    [Fact]
    public void Half_day_is_half_and_only_for_one_working_day()
    {
        var day = new DateOnly(2026, 12, 7);
        LeaveDays.Count(day, day, true, NoHolidays, Sunday).Should().Be(0.5m);
        LeaveDays.Count(day, day, true, new HashSet<DateOnly> { day }, Sunday).Should().Be(0m);
        LeaveDays.Count(day, day.AddDays(1), true, NoHolidays, Sunday).Should().Be(0m);
    }

    [Fact]
    public void Skips_weekly_offs()
    {
        // Fri 11 Dec to Mon 14 Dec 2026 with Sunday off: Fri, Sat, Mon.
        LeaveDays.Count(new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 14), false, NoHolidays, Sunday).Should().Be(3m);
        var weekend = WeeklyOff.Parse("Saturday, Sunday");
        LeaveDays.Count(new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 14), false, NoHolidays, weekend).Should().Be(2m);
    }

    [Fact]
    public void Alternate_saturday_means_second_and_fourth()
    {
        var policy = WeeklyOff.Parse("Sunday,AlternateSaturday");
        policy.IsOff(new DateOnly(2026, 12, 5)).Should().BeFalse();  // 1st Saturday
        policy.IsOff(new DateOnly(2026, 12, 12)).Should().BeTrue();  // 2nd
        policy.IsOff(new DateOnly(2026, 12, 19)).Should().BeFalse(); // 3rd
        policy.IsOff(new DateOnly(2026, 12, 26)).Should().BeTrue();  // 4th
        policy.IsOff(new DateOnly(2026, 12, 13)).Should().BeTrue();  // Sunday
        WeeklyOff.Parse("nonsense").IsOff(new DateOnly(2026, 12, 13)).Should().BeTrue();
    }

    [Fact]
    public void Reversed_range_counts_nothing()
    {
        LeaveDays.Count(new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 7), false, NoHolidays, Sunday).Should().Be(0m);
    }

    [Fact]
    public void Validator_rejects_long_half_days_and_leaves_the_leave_year_to_the_handler()
    {
        var validator = new ApplyLeaveCommandValidator();
        validator.Validate(new ApplyLeaveCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 12, 30), new DateOnly(2027, 1, 2), "Trip"))
            .IsValid.Should().BeTrue();
        validator.Validate(new ApplyLeaveCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 8), "Doctor", HalfDay: true))
            .IsValid.Should().BeFalse();
        validator.Validate(new ApplyLeaveCommand(FakeEntityIdResolver.Uuid(1), new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 7), "Doctor", HalfDay: true))
            .IsValid.Should().BeTrue();
    }

    [Fact]
    public void Cancelling_approved_leave_gives_the_days_back()
    {
        var balance = LeaveBalance.Create(1, 1, 2026, 12);
        balance.ReserveDays(3);
        balance.ApplyApproval(3);
        balance.AvailableDays.Should().Be(9);

        balance.RefundUsedDays(3);

        balance.UsedDays.Should().Be(0);
        balance.PendingDays.Should().Be(0);
        balance.AvailableDays.Should().Be(12);
    }

    [Fact]
    public void Balance_view_fills_in_quota_for_types_without_a_balance()
    {
        var annual = LeaveType.Create(1, "Annual", "AL", 12);
        annual.Id = 10;
        var sick = LeaveType.Create(1, "Sick", "SL", 6);
        sick.Id = 11;
        var old = LeaveType.Create(1, "Old", "OLD", 5);
        old.Id = 12;
        old.IsActive = false;
        var stored = LeaveBalance.Create(7, 10, 2026, 15);
        stored.ReserveDays(2);

        var rows = LeaveBalanceView.Build(FakeEntityIdResolver.Uuid(7), 2026, [sick, annual, old], [stored]);

        rows.Select(r => r.LeaveTypeCode).Should().Equal("AL", "SL");
        rows.Should().OnlyContain(r => r.EmployeeId == FakeEntityIdResolver.Uuid(7));
        rows[0].AllocatedDays.Should().Be(15);
        rows[0].AvailableDays.Should().Be(13);
        rows[1].Id.Should().BeNull();
        rows[1].AvailableDays.Should().Be(6);
    }
}
