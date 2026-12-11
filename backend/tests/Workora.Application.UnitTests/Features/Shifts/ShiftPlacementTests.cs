using FluentAssertions;
using Moq;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Application.Features.Shifts.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Shifts;

public class ShiftPlacementTests
{
    private static readonly DateOnly Dec1 = new(2026, 12, 1);

    private static IShiftRosterRepository NoRosters()
    {
        var rosters = new Mock<IShiftRosterRepository>();
        rosters.Setup(r => r.GetRunningFromAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<EmployeeRoster>());
        return rosters.Object;
    }

    [Fact]
    public async Task Running_assignment_ends_the_day_before_and_a_later_one_is_cancelled()
    {
        var running = EmployeeShiftAssignment.Create(7, 1, new DateOnly(2026, 11, 1));
        var later = EmployeeShiftAssignment.Create(7, 2, new DateOnly(2026, 12, 5));
        var added = new List<EmployeeShiftAssignment>();
        var repo = new Mock<IShiftRepository>();
        repo.Setup(r => r.GetOpenAssignmentsAsync(7, Dec1, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { running, later });
        repo.Setup(r => r.AssignShiftAsync(It.IsAny<EmployeeShiftAssignment>(), It.IsAny<CancellationToken>()))
            .Callback<EmployeeShiftAssignment, CancellationToken>((a, _) => added.Add(a))
            .Returns(Task.CompletedTask);

        await ShiftPlacement.PlaceAsync(repo.Object, NoRosters(), 7, 3, Dec1, null, CancellationToken.None);

        running.EffectiveTo.Should().Be(new DateOnly(2026, 11, 30));
        running.IsActive.Should().BeTrue("an ended assignment still applies up to its last day");
        later.IsActive.Should().BeFalse();
        added.Should().ContainSingle(a => a.ShiftId == 3 && a.EffectiveFrom == Dec1 && a.EffectiveTo == null);
    }

    [Fact]
    public async Task Assignment_starting_after_a_fixed_end_is_kept()
    {
        var after = EmployeeShiftAssignment.Create(7, 2, new DateOnly(2027, 1, 1));
        var repo = new Mock<IShiftRepository>();
        repo.Setup(r => r.GetOpenAssignmentsAsync(7, Dec1, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { after });

        await ShiftPlacement.PlaceAsync(repo.Object, NoRosters(), 7, 3, Dec1, new DateOnly(2026, 12, 31), CancellationToken.None);

        after.IsActive.Should().BeTrue();
        after.EffectiveTo.Should().BeNull();
    }

    [Theory]
    [InlineData("09:00", "18:00", false, 60, 8.0)]
    [InlineData("22:00", "06:00", true, 30, 7.5)]
    public void Expected_work_hours_subtract_the_break(string start, string end, bool night, int brk, double hours)
    {
        var shift = Shift.Create(1, "S", "S", TimeOnly.Parse(start), TimeOnly.Parse(end), night, 15, brk);
        shift.ExpectedWorkHours.Should().Be((decimal)hours);
    }

    [Theory]
    [InlineData("09:00", "08:00", false, 60, "EndTime")]
    [InlineData("22:00", "23:00", true, 60, "EndTime")]
    [InlineData("09:00", "09:00", false, 0, "EndTime")]
    [InlineData("09:00", "10:00", false, 60, "BreakMinutes")]
    public async Task Validator_rejects_bad_timings(string start, string end, bool night, int brk, string field)
    {
        var cmd = new CreateShiftCommand(FakeEntityIdResolver.Uuid(1), "Shift", "S1", TimeOnly.Parse(start), TimeOnly.Parse(end), night, 15, brk, null, null);
        var result = await new CreateShiftCommandValidator(new FakeEntityIdResolver()).ValidateAsync(cmd);
        result.Errors.Should().Contain(e => e.PropertyName == field);
    }

    [Fact]
    public async Task Validator_accepts_a_night_shift()
    {
        var cmd = new CreateShiftCommand(FakeEntityIdResolver.Uuid(1), "Night", "N", new TimeOnly(22, 0), new TimeOnly(6, 0), true, 15, 30, null, null);
        (await new CreateShiftCommandValidator(new FakeEntityIdResolver()).ValidateAsync(cmd)).IsValid.Should().BeTrue();
    }
}
