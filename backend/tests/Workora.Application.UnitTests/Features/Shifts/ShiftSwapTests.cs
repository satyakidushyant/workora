using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Application.Features.Shifts.Handlers;
using Workora.Application.Features.Shifts.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Shifts;

public class ShiftSwapTests
{
    private const int Company = 5;
    private const int Asha = 1;
    private const int Ravi = 2;
    private const int Hana = 3;
    private const int Day = 10;
    private const int Night = 20;
    private static readonly DateTimeOffset Now = new(2027, 3, 1, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly SwapDay = new(2027, 3, 10);

    private readonly Mock<IShiftSwapRepository> _swaps = new();
    private readonly Mock<IShiftRepository> _shifts = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly List<EmployeeShiftAssignment> _added = new();
    private ShiftSwap? _saved;

    public ShiftSwapTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _employees.Setup(e => e.GetByUuidAsync(FakeEntityIdResolver.Uuid(Ravi), It.IsAny<CancellationToken>())).ReturnsAsync(Person(Ravi, "Ravi"));
        _swaps.Setup(s => s.GetEmployeesWithOpenSwapAsync(Company, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<int>());
        _swaps.Setup(s => s.AddAsync(It.IsAny<ShiftSwap>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ShiftSwap s, CancellationToken _) => { _saved = s; return s; });
        _shifts.Setup(s => s.AssignShiftAsync(It.IsAny<EmployeeShiftAssignment>(), It.IsAny<CancellationToken>()))
            .Callback((EmployeeShiftAssignment a, CancellationToken _) => _added.Add(a)).Returns(Task.CompletedTask);
        As(Asha, hr: false);
    }

    private static void Set(object o, string name, object? value)
    {
        for (var t = o.GetType(); t != null; t = t.BaseType)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
            if (p != null) { p.SetValue(o, value); return; }
        }
    }

    private static Employee Person(int id, string first)
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(e, "Id", id);
        Set(e, "Uuid", FakeEntityIdResolver.Uuid(id));
        Set(e, "CompanyId", Company);
        Set(e, "FirstName", first);
        Set(e, "LastName", "K");
        Set(e, "EmployeeCode", $"E{id}");
        Set(e, "EmploymentStatus", EmploymentStatus.Active);
        return e;
    }

    private static Shift Shift(int id, string name)
    {
        var s = (Shift)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Shift));
        Set(s, "Id", id);
        Set(s, "CompanyId", Company);
        Set(s, "Name", name);
        Set(s, "Code", name.ToUpperInvariant());
        return s;
    }

    private void As(int? employeeId, bool hr)
    {
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(((Employee?)(employeeId.HasValue ? Person(employeeId.Value, "Me") : null), (string?)null));
        _currentUser.Setup(c => c.HasPermission(It.IsAny<string>())).Returns((string p) => hr && p == "shifts.manage");
    }

    private void OnShift(int employeeId, int shiftId, DateOnly from, DateOnly? to = null) =>
        _shifts.Setup(s => s.GetActiveAssignmentAsync(employeeId, SwapDay, It.IsAny<CancellationToken>()))
            .ReturnsAsync(EmployeeShiftAssignment.Create(employeeId, shiftId, from, to));

    private ShiftSwap Swap(ShiftSwapStatus status = ShiftSwapStatus.WithColleague)
    {
        var swap = ShiftSwap.Create(Company, Asha, Ravi, SwapDay, Day, Night, "Exam", Now);
        Set(swap, "Id", 7);
        Set(swap, "Requester", Person(Asha, "Asha"));
        Set(swap, "Colleague", Person(Ravi, "Ravi"));
        Set(swap, "RequesterShift", Shift(Day, "Day"));
        Set(swap, "ColleagueShift", Shift(Night, "Night"));
        if (status != ShiftSwapStatus.WithColleague) swap.Accept(null, Now);
        _swaps.Setup(s => s.GetInCompanyAsync(Company, 7, It.IsAny<CancellationToken>())).ReturnsAsync(swap);
        return swap;
    }

    private ShiftSwapHandlers Handlers() => new(_swaps.Object, _shifts.Object, _employees.Object, _users.Object, _self.Object, _currentUser.Object,
        _tenant.Object, _clock.Object, _notifier.Object, _unitOfWork.Object, new FakeEntityIdResolver());

    [Fact]
    public async Task Asking_records_both_shifts_and_tells_the_colleague()
    {
        OnShift(Asha, Day, new DateOnly(2027, 1, 1));
        OnShift(Ravi, Night, new DateOnly(2027, 1, 1));
        _swaps.Setup(s => s.GetInCompanyAsync(Company, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            Set(_saved!, "Requester", Person(Asha, "Asha"));
            Set(_saved!, "Colleague", Person(Ravi, "Ravi"));
            Set(_saved!, "RequesterShift", Shift(Day, "Day"));
            Set(_saved!, "ColleagueShift", Shift(Night, "Night"));
            return _saved;
        });

        var result = await Handlers().Handle(new RequestShiftSwapCommand(FakeEntityIdResolver.Uuid(Ravi), SwapDay, " Exam "), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _saved!.Status.Should().Be(ShiftSwapStatus.WithColleague);
        _saved.RequesterShiftId.Should().Be(Day);
        _saved.ColleagueShiftId.Should().Be(Night);
        _saved.Reason.Should().Be("Exam");
        result.Data!.CanCancel.Should().BeTrue();
        _notifier.Verify(n => n.NotifyAsync(It.Is<NotificationRecipients>(r => r.EmployeeIds.Contains(Ravi)), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Nobody_swaps_with_themselves_or_with_someone_unknown()
    {
        var self = await Handlers().Handle(new RequestShiftSwapCommand(FakeEntityIdResolver.Uuid(Asha), SwapDay, "x"), CancellationToken.None);
        self.Errors.Should().ContainSingle(e => e.Field == "colleagueId" && e.Message == ShiftSwapMessages.SelfSwap);

        var unknown = await Handlers().Handle(new RequestShiftSwapCommand(Guid.NewGuid(), SwapDay, "x"), CancellationToken.None);
        unknown.Errors.Should().ContainSingle(e => e.Field == "colleagueId" && e.Message == ShiftSwapMessages.ColleagueNotFound);
        _saved.Should().BeNull();
    }

    [Theory]
    [InlineData(0, "swapDate")]
    [InlineData(61, "swapDate")]
    public async Task The_day_must_be_ahead_and_within_sixty_days(int daysAhead, string field)
    {
        var result = await Handlers().Handle(new RequestShiftSwapCommand(FakeEntityIdResolver.Uuid(Ravi), DateOnly.FromDateTime(Now.UtcDateTime).AddDays(daysAhead), "x"), CancellationToken.None);

        result.Errors.Should().Contain(e => e.Field == field);
    }

    [Fact]
    public async Task The_same_shift_or_no_shift_is_refused()
    {
        OnShift(Asha, Day, new DateOnly(2027, 1, 1));
        OnShift(Ravi, Day, new DateOnly(2027, 1, 1));
        (await Handlers().Handle(new RequestShiftSwapCommand(FakeEntityIdResolver.Uuid(Ravi), SwapDay, "x"), CancellationToken.None)).Message.Should().Contain("same shift");

        _shifts.Setup(s => s.GetActiveAssignmentAsync(Asha, SwapDay, It.IsAny<CancellationToken>())).ReturnsAsync((EmployeeShiftAssignment?)null);
        (await Handlers().Handle(new RequestShiftSwapCommand(FakeEntityIdResolver.Uuid(Ravi), SwapDay, "x"), CancellationToken.None)).Message.Should().Contain("no shift");
    }

    [Fact]
    public async Task Someone_already_in_an_open_swap_that_day_is_refused()
    {
        OnShift(Asha, Day, new DateOnly(2027, 1, 1));
        OnShift(Ravi, Night, new DateOnly(2027, 1, 1));
        _swaps.Setup(s => s.GetEmployeesWithOpenSwapAsync(Company, SwapDay, It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<int> { Ravi });

        (await Handlers().Handle(new RequestShiftSwapCommand(FakeEntityIdResolver.Uuid(Ravi), SwapDay, "x"), CancellationToken.None)).Errors.Should().Contain(e => e.Field == "swapDate");
    }

    [Fact]
    public async Task Only_the_colleague_answers_and_acceptance_goes_to_hr()
    {
        var swap = Swap();
        (await Handlers().Handle(new AnswerShiftSwapCommand(FakeEntityIdResolver.Uuid(7), true, null), CancellationToken.None)).Message.Should().Be(ShiftSwapMessages.NotAllowed);

        As(Ravi, hr: false);
        var result = await Handlers().Handle(new AnswerShiftSwapCommand(FakeEntityIdResolver.Uuid(7), true, "Fine"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        swap.Status.Should().Be(ShiftSwapStatus.WithHr);
        swap.ColleagueNote.Should().Be("Fine");
        _notifier.Verify(n => n.NotifyAsync(It.Is<NotificationRecipients>(r => r.Permission == "shifts.manage"), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Hr_approval_swaps_the_two_rosters_for_that_day_only()
    {
        var swap = Swap(ShiftSwapStatus.WithHr);
        var ashaRoster = EmployeeShiftAssignment.Create(Asha, Day, new DateOnly(2027, 1, 1));
        var raviRoster = EmployeeShiftAssignment.Create(Ravi, Night, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31));
        _shifts.Setup(s => s.GetActiveAssignmentAsync(Asha, SwapDay, It.IsAny<CancellationToken>())).ReturnsAsync(ashaRoster);
        _shifts.Setup(s => s.GetActiveAssignmentAsync(Ravi, SwapDay, It.IsAny<CancellationToken>())).ReturnsAsync(raviRoster);
        As(Hana, hr: true);

        var result = await Handlers().Handle(new ApproveShiftSwapCommand(FakeEntityIdResolver.Uuid(7), "OK"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        swap.Status.Should().Be(ShiftSwapStatus.Approved);
        ashaRoster.EffectiveTo.Should().Be(SwapDay.AddDays(-1));
        raviRoster.EffectiveTo.Should().Be(SwapDay.AddDays(-1));
        _added.Should().ContainEquivalentOf(new { EmployeeId = Asha, ShiftId = Night, EffectiveFrom = SwapDay, EffectiveTo = (DateOnly?)SwapDay });
        _added.Should().ContainEquivalentOf(new { EmployeeId = Asha, ShiftId = Day, EffectiveFrom = SwapDay.AddDays(1), EffectiveTo = (DateOnly?)null });
        _added.Should().ContainEquivalentOf(new { EmployeeId = Ravi, ShiftId = Day, EffectiveFrom = SwapDay, EffectiveTo = (DateOnly?)SwapDay });
        _added.Should().ContainEquivalentOf(new { EmployeeId = Ravi, ShiftId = Night, EffectiveFrom = SwapDay.AddDays(1), EffectiveTo = (DateOnly?)new DateOnly(2027, 3, 31) });
    }

    [Fact]
    public async Task A_roster_changed_since_the_request_is_refused()
    {
        var swap = Swap(ShiftSwapStatus.WithHr);
        OnShift(Asha, 99, new DateOnly(2027, 1, 1));
        OnShift(Ravi, Night, new DateOnly(2027, 1, 1));
        As(Hana, hr: true);

        (await Handlers().Handle(new ApproveShiftSwapCommand(FakeEntityIdResolver.Uuid(7), null), CancellationToken.None)).Message.Should().Be(ShiftSwapMessages.RosterChanged);
        swap.Status.Should().Be(ShiftSwapStatus.WithHr);
        _added.Should().BeEmpty();
    }

    [Fact]
    public async Task Hr_cannot_decide_a_swap_they_are_part_of()
    {
        Swap(ShiftSwapStatus.WithHr);
        As(Ravi, hr: true);

        (await Handlers().Handle(new ApproveShiftSwapCommand(FakeEntityIdResolver.Uuid(7), null), CancellationToken.None)).Message.Should().Be(ShiftSwapMessages.NotAllowed);
        (await Handlers().Handle(new RejectShiftSwapCommand(FakeEntityIdResolver.Uuid(7), null), CancellationToken.None)).Message.Should().Be(ShiftSwapMessages.NotAllowed);
    }

    [Fact]
    public async Task Someone_not_involved_does_not_see_it()
    {
        Swap();
        As(Hana, hr: false);

        (await Handlers().Handle(new CancelShiftSwapCommand(FakeEntityIdResolver.Uuid(7)), CancellationToken.None)).Message.Should().Be(ShiftSwapMessages.NotFound);
    }

    [Fact]
    public async Task The_requester_withdraws_an_open_swap()
    {
        var swap = Swap(ShiftSwapStatus.WithHr);

        (await Handlers().Handle(new CancelShiftSwapCommand(FakeEntityIdResolver.Uuid(7)), CancellationToken.None)).IsSuccess.Should().BeTrue();
        swap.Status.Should().Be(ShiftSwapStatus.Cancelled);
    }

    [Fact]
    public void Steps_happen_in_order()
    {
        var swap = ShiftSwap.Create(Company, Asha, Ravi, SwapDay, Day, Night, "x", Now);
        swap.Invoking(s => s.Approve("HR", null, Now)).Should().Throw<DomainException>();
        swap.Decline(null, Now);
        swap.IsOpen.Should().BeFalse();
        swap.Invoking(s => s.Accept(null, Now)).Should().Throw<DomainException>();
        swap.Invoking(s => s.Reject("HR", null, Now)).Should().Throw<DomainException>();
        swap.Invoking(s => s.Cancel(Now)).Should().Throw<DomainException>();
    }

    [Fact]
    public async Task A_single_day_placement_on_the_first_day_of_an_assignment_cancels_it_and_resumes_after()
    {
        var roster = EmployeeShiftAssignment.Create(Asha, Day, SwapDay, new DateOnly(2027, 3, 12));
        _shifts.Setup(s => s.GetActiveAssignmentAsync(Asha, SwapDay, It.IsAny<CancellationToken>())).ReturnsAsync(roster);

        await ShiftPlacement.PlaceForDayAsync(_shifts.Object, Asha, Night, SwapDay, CancellationToken.None);

        roster.IsActive.Should().BeFalse();
        _added.Should().HaveCount(2);
        _added.Should().ContainEquivalentOf(new { ShiftId = Day, EffectiveFrom = SwapDay.AddDays(1), EffectiveTo = (DateOnly?)new DateOnly(2027, 3, 12) });
    }

    [Fact]
    public void The_reason_is_required()
    {
        new RequestShiftSwapCommandValidator().Validate(new RequestShiftSwapCommand(Guid.Empty, default, " ")).Errors.Select(e => e.PropertyName)
            .Should().Contain(new[] { "ColleagueId", "SwapDate", "Reason" });
    }
}
