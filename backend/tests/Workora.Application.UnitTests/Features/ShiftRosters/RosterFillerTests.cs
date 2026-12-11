using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using static Workora.Application.UnitTests.Features.ShiftRosters.RosterTestData;

namespace Workora.Application.UnitTests.Features.ShiftRosters;

public class RosterFillerTests
{
    private const int Asha = 7;

    private readonly Mock<IShiftRepository> _shifts = new();
    private readonly Mock<IShiftRosterRepository> _rosters = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<EmployeeShiftAssignment> _added = new();
    private readonly RosterFiller _filler;

    public RosterFillerTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _shifts.Setup(s => s.AssignShiftAsync(It.IsAny<EmployeeShiftAssignment>(), It.IsAny<CancellationToken>()))
            .Callback((EmployeeShiftAssignment a, CancellationToken _) => _added.Add(a)).Returns(Task.CompletedTask);
        _shifts.Setup(s => s.GetOpenAssignmentsAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<EmployeeShiftAssignment>());
        _rosters.Setup(r => r.GetRunningFromAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeRoster>());
        _filler = new RosterFiller(_shifts.Object, _rosters.Object, _clock.Object, _unitOfWork.Object);
    }

    private static DateOnly Dec(int day) => new(2026, 12, day);

    private void Open(params EmployeeShiftAssignment[] rows) =>
        _shifts.Setup(s => s.GetOpenAssignmentsAsync(Asha, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(rows);

    [Fact]
    public void Horizon_is_90_days_after_today_in_india()
    {
        // 20:00 UTC on 9 December is already 10 December in India.
        _clock.Setup(c => c.UtcNow).Returns(new DateTimeOffset(2026, 12, 9, 20, 0, 0, TimeSpan.Zero));

        _filler.Today().Should().Be(Dec(10));
        _filler.Horizon().Should().Be(new DateOnly(2027, 3, 10));
    }

    [Fact]
    public async Task Start_ends_the_running_shift_cancels_later_ones_ends_other_rosters_and_fills_to_the_horizon()
    {
        var running = EmployeeShiftAssignment.Create(Asha, 9, new DateOnly(2026, 11, 1));
        var later = EmployeeShiftAssignment.Create(Asha, 9, Dec(20));
        Open(running, later);
        var oldRoster = OnRoster(1, Asha, Roster(20, NightShift), new DateOnly(2026, 11, 1));
        var futureRoster = OnRoster(2, Asha, Roster(21, NightShift), Dec(28));
        _rosters.Setup(r => r.GetRunningFromAsync(Asha, Dec(12), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeRoster> { oldRoster, futureRoster });
        var roster = Roster(10, DayShift, null);
        var employeeRoster = OnRoster(3, Asha, roster, Dec(12));

        await _filler.StartAsync(employeeRoster, roster, CancellationToken.None);

        running.EffectiveTo.Should().Be(Dec(11));
        running.IsActive.Should().BeTrue();
        later.IsActive.Should().BeFalse();
        oldRoster.EndDate.Should().Be(Dec(11));
        oldRoster.IsActive.Should().BeTrue("it ran until the day before");
        futureRoster.IsActive.Should().BeFalse("a roster that had not started yet is cancelled");
        _added.Should().HaveCount(45).And.OnlyContain(a => a.ShiftId == DayShift && a.EffectiveFrom == a.EffectiveTo);
        _added[0].EffectiveFrom.Should().Be(Dec(12));
        _added[^1].EffectiveFrom.Should().Be(new DateOnly(2027, 3, 10));
        employeeRoster.FilledUntil.Should().Be(new DateOnly(2027, 3, 10));
    }

    [Fact]
    public async Task Fill_adds_only_the_days_after_the_last_filled_one()
    {
        var roster = Roster(10, DayShift);
        var employeeRoster = OnRoster(3, Asha, roster, Dec(1));
        employeeRoster.MarkFilled(Dec(20));

        await _filler.FillAsync(employeeRoster, roster, Dec(25), CancellationToken.None);
        await _filler.FillAsync(employeeRoster, roster, Dec(22), CancellationToken.None);

        _added.Should().ContainSingle(a => a.ShiftId == DayShift && a.EffectiveFrom == Dec(21) && a.EffectiveTo == Dec(25));
        employeeRoster.FilledUntil.Should().Be(Dec(25));
    }

    [Fact]
    public async Task Fill_stops_at_the_end_date()
    {
        var roster = Roster(10, DayShift);
        var employeeRoster = OnRoster(3, Asha, roster, Dec(12));
        employeeRoster.End(Dec(15));

        await _filler.FillAsync(employeeRoster, roster, Dec(31), CancellationToken.None);

        _added.Should().ContainSingle(a => a.EffectiveFrom == Dec(12) && a.EffectiveTo == Dec(15));
        employeeRoster.FilledUntil.Should().Be(Dec(15));
    }

    [Fact]
    public async Task End_cancels_later_rows_and_shortens_the_one_running_over_the_end()
    {
        var roster = Roster(10, DayShift);
        var employeeRoster = OnRoster(3, Asha, roster, Dec(1));
        employeeRoster.MarkFilled(Dec(31));
        var before = EmployeeShiftAssignment.Create(Asha, 9, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var first = EmployeeShiftAssignment.Create(Asha, DayShift, Dec(1), Dec(5));
        var spanning = EmployeeShiftAssignment.Create(Asha, NightShift, Dec(6), Dec(10));
        var after = EmployeeShiftAssignment.Create(Asha, DayShift, Dec(11), Dec(31));
        var fixedLater = EmployeeShiftAssignment.Create(Asha, 9, new DateOnly(2027, 1, 5));
        Open(before, first, spanning, after, fixedLater);

        await _filler.EndAsync(employeeRoster, Dec(8), CancellationToken.None);

        employeeRoster.EndDate.Should().Be(Dec(8));
        employeeRoster.FilledUntil.Should().Be(Dec(8));
        employeeRoster.IsActive.Should().BeTrue();
        first.EffectiveTo.Should().Be(Dec(5));
        spanning.EffectiveTo.Should().Be(Dec(8));
        spanning.IsActive.Should().BeTrue();
        after.IsActive.Should().BeFalse();
        fixedLater.IsActive.Should().BeTrue("rows after the roster's filled days are not the roster's");
        before.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Ending_before_the_start_cancels_the_roster_and_its_rows()
    {
        var roster = Roster(10, DayShift);
        var employeeRoster = OnRoster(3, Asha, roster, Dec(12));
        employeeRoster.MarkFilled(Dec(31));
        var row = EmployeeShiftAssignment.Create(Asha, DayShift, Dec(12), Dec(31));
        Open(row);

        await _filler.EndAsync(employeeRoster, Dec(11), CancellationToken.None);

        employeeRoster.IsActive.Should().BeFalse();
        employeeRoster.EndDate.Should().Be(Dec(11));
        row.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Daily_extension_fills_each_due_roster_and_saves_once()
    {
        var roster = Roster(10, DayShift);
        var employeeRoster = OnRoster(3, Asha, roster, Dec(1));
        employeeRoster.MarkFilled(new DateOnly(2027, 3, 1));
        _rosters.Setup(r => r.GetDueForFillAsync(Today, new DateOnly(2027, 3, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeRoster> { employeeRoster });

        var extended = await _filler.ExtendDueAsync(CancellationToken.None);

        extended.Should().Be(1);
        _added.Should().ContainSingle(a => a.EffectiveFrom == new DateOnly(2027, 3, 2) && a.EffectiveTo == new DateOnly(2027, 3, 10));
        employeeRoster.FilledUntil.Should().Be(new DateOnly(2027, 3, 10));
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_fixed_shift_ends_the_running_roster_the_day_before_and_its_later_rows()
    {
        var roster = Roster(10, DayShift);
        var employeeRoster = OnRoster(3, Asha, roster, Dec(1));
        employeeRoster.MarkFilled(Dec(31));
        var rosterRow = EmployeeShiftAssignment.Create(Asha, DayShift, Dec(1), Dec(31));
        Open(rosterRow);
        _rosters.Setup(r => r.GetRunningFromAsync(Asha, Dec(15), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeRoster> { employeeRoster });

        await ShiftPlacement.PlaceAsync(_shifts.Object, _rosters.Object, Asha, 9, Dec(15), null, CancellationToken.None);

        employeeRoster.EndDate.Should().Be(Dec(14));
        rosterRow.EffectiveTo.Should().Be(Dec(14));
        rosterRow.IsActive.Should().BeTrue();
        _added.Should().ContainSingle(a => a.ShiftId == 9 && a.EffectiveFrom == Dec(15) && a.EffectiveTo == null);
    }

    [Fact]
    public async Task A_fixed_shift_that_ends_before_a_later_roster_starts_keeps_it()
    {
        var later = OnRoster(3, Asha, Roster(10, DayShift), new DateOnly(2027, 1, 1));
        _rosters.Setup(r => r.GetRunningFromAsync(Asha, Dec(15), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeRoster> { later });

        await ShiftPlacement.PlaceAsync(_shifts.Object, _rosters.Object, Asha, 9, Dec(15), Dec(20), CancellationToken.None);

        later.EndDate.Should().BeNull();
        later.IsActive.Should().BeTrue();
    }
}
