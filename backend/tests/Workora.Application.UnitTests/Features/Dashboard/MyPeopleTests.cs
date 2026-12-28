using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Dashboard.Handlers;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.Dashboard;

/// <summary>The employee dashboard's people widgets (FR-AC.11).</summary>
public class MyPeopleTests
{
    private const int Company = 1;
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 11);

    private readonly Mock<IMyPeopleReader> _people = new();
    private readonly Mock<IAnnouncementRepository> _announcements = new();
    private readonly Mock<ISelfServiceEmployeeResolver> _self = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<IDateTimeProvider> _clock = new();

    public MyPeopleTests()
    {
        _tenant.Setup(t => t.HasTenant).Returns(true);
        _tenant.Setup(t => t.CompanyId).Returns(Company);
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _people.Setup(p => p.PeopleDatesAsync(Company, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<PeopleDatesRow> { new(Guid.NewGuid(), "Asha", "Rao", "Engineer", new DateOnly(1991, 12, 12), new DateOnly(2020, 12, 11)) });
        _people.Setup(p => p.OutTodayAsync(Company, It.IsAny<int?>(), It.IsAny<int?>(), Today, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(),
                20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OutTodayRow>
            {
                new(8, Guid.NewGuid(), "Ravi", "K", "Sales", OutOfOfficeReason.Field, null, "Demo", "Acme"),
                new(9, Guid.NewGuid(), "Meena", "S", "HR", OutOfOfficeReason.Leave, "Sick Leave", null, null)
            });
        _people.Setup(p => p.UpcomingHolidaysAsync(Company, It.IsAny<int?>(), Today, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Holiday> { Holiday.Create(Company, "Christmas", new DateOnly(2026, 12, 25), HolidayType.Public) });
        _people.Setup(p => p.RecentLeavesAsync(It.IsAny<int>(), 5, It.IsAny<CancellationToken>())).ReturnsAsync(new List<RecentLeaveRow>
        {
            new(40, Guid.NewGuid(), "CL", "Casual Leave", new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 4), 2m, LeaveRequestStatus.Approved)
        });
        _announcements.Setup(a => a.GetCurrentAsync(Company, Today, It.IsAny<int?>(), 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Announcement> { Announcement.Create(Company, null, "Welcome", "Hello", Today, null, false, null, "HR") });
    }

    private GetMyPeopleQueryHandler Handler() => new(_people.Object, _announcements.Object, _self.Object, _tenant.Object, _clock.Object);

    private static Employee Me(int id, int branchId)
    {
        var e = Employee.Create(Company, "E1", "Me", "Self", EmailAddress.Create("me@example.test"), null, "N1", new DateOnly(1990, 1, 1), Gender.Female,
            MaritalStatus.Single, new DateOnly(2020, 1, 1), 1, 1, branchId);
        typeof(Employee).GetProperty("Id")!.SetValue(e, id);
        return e;
    }

    [Fact]
    public async Task An_employee_gets_their_branch_and_their_own_leave_and_is_not_counted_out()
    {
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((Me(7, 3), (string?)null));

        var r = await Handler().Handle(new GetMyPeopleQuery(), CancellationToken.None);

        r.IsSuccess.Should().BeTrue();
        r.Data!.Birthdays.Should().ContainSingle(b => b.Date == new DateOnly(2026, 12, 12) && b.DaysAway == 1);
        r.Data.Anniversaries.Should().ContainSingle(a => a.Years == 6 && a.IsToday);
        r.Data.Holidays.Should().ContainSingle(h => h.Name == "Christmas" && h.DayOfWeek == "Friday" && h.Type == HolidayType.Public);
        r.Data.OutToday.Select(o => (o.Reason, o.Detail)).Should().Equal(("field", "Demo (Acme)"), ("leave", "Sick Leave"));
        r.Data.RecentLeaves.Should().ContainSingle(l => l.Id != Guid.Empty && l.LeaveTypeCode == "CL");
        r.Data.Announcements.Should().ContainSingle(a => a.Title == "Welcome" && a.IsCurrent);
        _people.Verify(p => p.OutTodayAsync(Company, 3, 7, Today, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), 20, It.IsAny<CancellationToken>()));
        _people.Verify(p => p.UpcomingHolidaysAsync(Company, 3, Today, 5, It.IsAny<CancellationToken>()));
        _people.Verify(p => p.RecentLeavesAsync(7, 5, It.IsAny<CancellationToken>()));
        _announcements.Verify(a => a.GetCurrentAsync(Company, Today, 3, 10, It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Without_an_employee_record_there_is_no_own_leave_and_only_company_wide_holidays_and_announcements()
    {
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(((Employee?)null, "Your account is not linked to an employee."));

        var r = await Handler().Handle(new GetMyPeopleQuery(), CancellationToken.None);

        r.IsSuccess.Should().BeTrue();
        r.Data!.RecentLeaves.Should().BeEmpty();
        r.Data.Holidays.Should().HaveCount(1);
        r.Data.Announcements.Should().HaveCount(1);
        _people.Verify(p => p.RecentLeavesAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _people.Verify(p => p.UpcomingHolidaysAsync(Company, null, Today, 5, It.IsAny<CancellationToken>()));
        _announcements.Verify(a => a.GetCurrentAsync(Company, Today, null, 10, It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task An_employee_of_another_company_counts_as_none_here()
    {
        var other = Me(7, 3);
        typeof(Employee).GetProperty("CompanyId")!.SetValue(other, 2);
        _self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((other, (string?)null));

        var r = await Handler().Handle(new GetMyPeopleQuery(), CancellationToken.None);

        r.Data!.RecentLeaves.Should().BeEmpty();
        _people.Verify(p => p.UpcomingHolidaysAsync(Company, null, Today, 5, It.IsAny<CancellationToken>()));
    }
}
