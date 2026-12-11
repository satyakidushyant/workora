using FluentAssertions;
using Moq;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using static Workora.Application.UnitTests.Features.ShiftRosters.RosterTestData;

namespace Workora.Application.UnitTests.Features.ShiftRosters;

public class EmployeeDaysOffTests
{
    private const int Asha = 7;
    private const int Ravi = 8;

    // The branch has the default weekly off (Sunday). Asha works day, day, off from Monday 7 December 2026:
    // Wednesday 9 and Saturday 12 are her days off, Sunday 13 is a working day.
    private static readonly DateOnly Sunday6 = new(2026, 12, 6);
    private static readonly DateOnly Monday7 = new(2026, 12, 7);
    private static readonly DateOnly Wednesday9 = new(2026, 12, 9);
    private static readonly DateOnly Sunday13 = new(2026, 12, 13);

    private readonly Mock<IShiftRosterRepository> _rosters = new();
    private readonly Mock<IGenericRepository<SystemSetting>> _settings = new();
    private readonly Mock<IWeeklyOffPolicyRepository> _policies = new();
    private readonly Mock<IHolidayRepository> _holidays = new();
    private readonly Employee _asha = Person(Asha, "Asha");
    private readonly Employee _ravi = Person(Ravi, "Ravi");
    private readonly EmployeeDaysOff _daysOff;

    public EmployeeDaysOffTests()
    {
        var onRoster = OnRoster(1, Asha, Roster(10, DayShift, DayShift, null), Monday7);
        _rosters.Setup(r => r.GetOverlappingAsync(ActiveCompany, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((int _, IReadOnlyCollection<int> ids, DateOnly from, DateOnly to, CancellationToken _) =>
                new[] { onRoster }.Where(r => ids.Contains(r.EmployeeId) && r.StartDate <= to).ToList());
        _holidays.Setup(h => h.GetHolidaysAsync(It.IsAny<int>(), It.IsAny<int?>(), ActiveCompany, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Holiday>());
        _daysOff = new EmployeeDaysOff(_rosters.Object, _settings.Object, _policies.Object);
    }

    private Task<Func<int, DateOnly, bool>> ForWeekAsync() => _daysOff.ForAsync(ActiveCompany, new[] { _asha, _ravi }, Sunday6, Sunday13, CancellationToken.None);

    [Fact]
    public async Task A_rostered_employee_is_off_on_the_rosters_off_days_not_the_branch_weekly_off()
    {
        var isOff = await ForWeekAsync();

        isOff(Asha, Wednesday9).Should().BeTrue("the roster has no shift that day");
        isOff(Asha, Sunday13).Should().BeFalse("the branch Sunday is a roster working day");
        isOff(Asha, Sunday6).Should().BeTrue("before the roster starts the branch weekly off applies");
    }

    [Fact]
    public async Task An_employee_not_on_a_roster_keeps_the_branch_weekly_off()
    {
        var isOff = await ForWeekAsync();

        isOff(Ravi, Wednesday9).Should().BeFalse();
        isOff(Ravi, Sunday13).Should().BeTrue();
        isOff(99, Sunday13).Should().BeFalse("an employee who was not asked about is never off");
    }

    [Fact]
    public async Task Leave_days_skip_the_rosters_off_days_and_count_its_sunday()
    {
        var isOff = await ForWeekAsync();
        var none = new HashSet<DateOnly>();

        LeaveDays.Count(Monday7, Sunday13, false, none, d => isOff(Asha, d)).Should().Be(5m);
        LeaveDays.Count(Monday7, Sunday13, false, none, d => isOff(Ravi, d)).Should().Be(6m);
        LeaveDays.Count(Monday7, Sunday13, false, none, WeeklyOff.Default).Should().Be(6m, "the branch-only count is unchanged");
    }

    [Fact]
    public async Task Loss_of_pay_ignores_an_absence_on_a_roster_off_day_but_counts_its_sunday()
    {
        var isOff = await ForWeekAsync();
        var none = new HashSet<DateOnly>();
        var marks = new[] { new LossOfPay.Mark(Wednesday9, AttendanceStatus.Absent), new LossOfPay.Mark(Sunday13, AttendanceStatus.Absent) };
        var unpaid = new[] { new LossOfPay.Leave(Monday7, Sunday13, 5m, false) };

        LossOfPay.Days(Monday7, Sunday13, [], marks, none, d => isOff(Asha, d)).Should().Be(1m);
        LossOfPay.Days(Monday7, Sunday13, [], marks, none, d => isOff(Ravi, d)).Should().Be(1m);
        LossOfPay.Days(Monday7, Sunday13, unpaid, [], none, d => isOff(Asha, d)).Should().Be(5m);
    }

    [Fact]
    public async Task Loss_of_pay_reader_reports_each_employees_own_days_off()
    {
        var reader = new LossOfPayReader(Mock.Of<ILeaveRequestRepository>(), Mock.Of<IAttendanceRepository>(), _holidays.Object, _daysOff);

        var off = await reader.DaysOffAsync(ActiveCompany,
            new[] { (_asha, Wednesday9), (_asha, Sunday13), (_ravi, Wednesday9), (_ravi, Sunday13) }, CancellationToken.None);

        off.Should().BeEquivalentTo(new[] { (Asha, Wednesday9), (Ravi, Sunday13) });
    }
}
