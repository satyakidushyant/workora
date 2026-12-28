using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Application.Features.ShiftRosters.Handlers;
using Workora.Application.Features.ShiftRosters.Validators;
using Workora.Application.Features.Shifts.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using static Workora.Application.UnitTests.Features.ShiftRosters.RosterTestData;

namespace Workora.Application.UnitTests.Features.ShiftRosters;

public class ShiftRosterCommandHandlerTests
{
    private const int Asha = 7;
    private const int Ravi = 8;

    private readonly Mock<IShiftRosterRepository> _rosters = new();
    private readonly Mock<IShiftRepository> _shifts = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<EmployeeShiftAssignment> _added = new();
    private readonly List<EmployeeRoster> _addedRosters = new();
    private readonly ShiftRoster _roster = Roster(10, DayShift, DayShift, NightShift, null);
    private readonly ShiftRosterCommandHandlers _handlers;

    public ShiftRosterCommandHandlerTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(ActiveCompany);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { ActiveCompany });
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _rosters.Setup(r => r.GetForUpdateAsync(_roster.Uuid, ActiveCompany, It.IsAny<CancellationToken>())).ReturnsAsync(_roster);
        _rosters.Setup(r => r.GetAsync(_roster.Uuid, ActiveCompany, It.IsAny<CancellationToken>())).ReturnsAsync(_roster);
        _rosters.Setup(r => r.CountPeopleAsync(ActiveCompany, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
        _rosters.Setup(r => r.GetRunningFromAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeRoster>());
        _rosters.Setup(r => r.AddEmployeeRosterAsync(It.IsAny<EmployeeRoster>(), It.IsAny<CancellationToken>()))
            .Callback((EmployeeRoster e, CancellationToken _) => _addedRosters.Add(e)).Returns(Task.CompletedTask);
        _shifts.Setup(s => s.GetByCompanyIdAsync(ActiveCompany, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Shift(DayShift, "DAY"), Shift(NightShift, "NIGHT") });
        _shifts.Setup(s => s.GetOpenAssignmentsAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<EmployeeShiftAssignment>());
        _shifts.Setup(s => s.AssignShiftAsync(It.IsAny<EmployeeShiftAssignment>(), It.IsAny<CancellationToken>()))
            .Callback((EmployeeShiftAssignment a, CancellationToken _) => _added.Add(a)).Returns(Task.CompletedTask);

        var filler = new RosterFiller(_shifts.Object, _rosters.Object, _clock.Object, _unitOfWork.Object);
        _handlers = new ShiftRosterCommandHandlers(_rosters.Object, _shifts.Object, filler, _tenant.Object, _clock.Object, _unitOfWork.Object,
            new FakeEntityIdResolver());
    }

    private void Employees(params Employee[] employees) =>
        _rosters.Setup(r => r.GetEmployeesAsync(ActiveCompany, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(employees.ToList());

    private AssignShiftRosterCommand Assign(DateOnly start, int startDay, params int[] ids) => new(_roster.Uuid, ids.Select(FakeEntityIdResolver.Uuid).ToList(), start, startDay);

    [Fact]
    public async Task Assigning_is_all_or_nothing()
    {
        Employees(Person(Asha, "Asha"), Person(Ravi, "Ravi", EmploymentStatus.Resigned));

        var result = await _handlers.Handle(Assign(Today, 1, Asha, Ravi), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("Ravi");
        _addedRosters.Should().BeEmpty();
        _added.Should().BeEmpty();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task An_employee_outside_the_company_stops_the_assignment()
    {
        Employees(Person(Asha, "Asha"));

        var result = await _handlers.Handle(Assign(Today, 1, Asha, 99), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "EmployeeIds");
        _addedRosters.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task Start_day_must_be_a_day_of_the_cycle(int startDay)
    {
        Employees(Person(Asha, "Asha"));

        var result = await _handlers.Handle(Assign(Today, startDay, Asha), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "StartDay");
        _addedRosters.Should().BeEmpty();
    }

    [Theory]
    [InlineData(-32)]
    [InlineData(366)]
    public async Task Start_date_must_be_within_a_month_back_and_a_year_ahead(int days)
    {
        Employees(Person(Asha, "Asha"));

        var result = await _handlers.Handle(Assign(Today.AddDays(days), 1, Asha), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "StartDate");
    }

    [Fact]
    public async Task Assigning_replaces_an_overlapping_roster_and_fills_ahead()
    {
        Employees(Person(Asha, "Asha"));
        var old = OnRoster(1, Asha, Roster(20, NightShift), new DateOnly(2026, 11, 1));
        _rosters.Setup(r => r.GetRunningFromAsync(Asha, Today, It.IsAny<CancellationToken>())).ReturnsAsync(new List<EmployeeRoster> { old });

        var result = await _handlers.Handle(Assign(Today, 3, Asha), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Assigned.Should().Be(1);
        result.Data.FilledUntil.Should().Be(Today.AddDays(90));
        old.EndDate.Should().Be(Today.AddDays(-1));
        _addedRosters.Should().ContainSingle(e => e.EmployeeId == Asha && e.StartDayIndex == 2 && e.StartDate == Today);
        // Starts on the night (day 3), then off, then two days.
        _added[0].Should().BeEquivalentTo(new { ShiftId = NightShift, EffectiveFrom = Today, EffectiveTo = (DateOnly?)Today });
        _added[1].Should().BeEquivalentTo(new { ShiftId = DayShift, EffectiveFrom = Today.AddDays(2), EffectiveTo = (DateOnly?)Today.AddDays(3) });
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Days_cannot_change_once_anyone_has_worked_the_roster()
    {
        _rosters.Setup(r => r.EverUsedAsync(_roster.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handlers.Handle(new UpdateShiftRosterCommand(_roster.Uuid, "Roster 10", null, Days(DayShift, null)),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "Days" && e.Message == ShiftRosterMessages.DaysInUse);
        _roster.CycleDays.Should().Be(4);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Name_can_change_while_people_are_on_the_roster()
    {
        _rosters.Setup(r => r.EverUsedAsync(_roster.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handlers.Handle(new UpdateShiftRosterCommand(_roster.Uuid, "Night crew", "Gate team",
            Days(DayShift, DayShift, NightShift, null)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Name.Should().Be("Night crew");
        result.Data.Days.Select(d => d.Day).Should().Equal(1, 2, 3, 4);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Days_change_in_place_when_nobody_is_on_the_roster()
    {
        var result = await _handlers.Handle(new UpdateShiftRosterCommand(_roster.Uuid, "Roster 10", null, Days(NightShift, null)),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _roster.ShiftIds.Should().Equal(NightShift, null);
        _roster.CycleDays.Should().Be(2);
    }

    [Fact]
    public async Task A_shift_of_another_company_is_refused()
    {
        var result = await _handlers.Handle(new CreateShiftRosterCommand("Gate", null, Days(DayShift, 77)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "Days" && e.Message == ShiftRosterMessages.ShiftNotAvailable);
    }

    [Fact]
    public async Task A_roster_anyone_has_worked_cannot_be_deleted()
    {
        _rosters.Setup(r => r.EverUsedAsync(_roster.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _handlers.Handle(new DeleteShiftRosterCommand(_roster.Uuid), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _roster.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task Ending_before_the_day_before_the_start_is_refused()
    {
        var employeeRoster = OnRoster(3, Asha, _roster, Today);
        _rosters.Setup(r => r.GetEmployeeRosterAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(employeeRoster);

        var result = await _handlers.Handle(new EndEmployeeRosterCommand(FakeEntityIdResolver.Uuid(3), Today.AddDays(-2)), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Field == "EndDate");
        employeeRoster.EndDate.Should().BeNull();
    }

    [Fact]
    public void Validator_checks_the_cycle()
    {
        var validator = new CreateShiftRosterCommandValidator();

        validator.Validate(new CreateShiftRosterCommand("Gate", null, new List<Guid?>())).Errors.Should().Contain(e => e.PropertyName == "Days");
        validator.Validate(new CreateShiftRosterCommand("Gate", null, Days(null, null))).Errors.Should()
            .Contain(e => e.ErrorMessage == ShiftRosterMessages.NeedsWorkingDay);
        validator.Validate(new CreateShiftRosterCommand("Gate", null, Days(Enumerable.Repeat<int?>(DayShift, 57).ToArray()))).IsValid.Should().BeFalse();
        validator.Validate(new CreateShiftRosterCommand("Gate", null, Days(Enumerable.Repeat<int?>(DayShift, 56).ToArray()))).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validator_limits_how_many_employees_are_assigned_at_once()
    {
        var validator = new AssignShiftRosterCommandValidator();

        validator.Validate(new AssignShiftRosterCommand(Guid.NewGuid(), new List<Guid>(), Today, 1)).IsValid.Should().BeFalse();
        validator.Validate(new AssignShiftRosterCommand(Guid.NewGuid(), Enumerable.Range(1, 501).Select(FakeEntityIdResolver.Uuid).ToList(), Today, 1)).IsValid.Should().BeFalse();
        validator.Validate(new AssignShiftRosterCommand(Guid.NewGuid(), Enumerable.Range(1, 500).Select(FakeEntityIdResolver.Uuid).ToList(), Today, 1)).IsValid.Should().BeTrue();
    }
}
