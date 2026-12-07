using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Xunit;

namespace Workora.Application.UnitTests.Features.Leave;

public class LeaveYearTests
{
    private static readonly LeaveYear April = new(4, true);

    [Theory]
    [InlineData(2026, 4, 1, 2026)]
    [InlineData(2027, 3, 31, 2026)]
    [InlineData(2026, 12, 30, 2026)]
    [InlineData(2026, 3, 31, 2025)]
    public void A_day_belongs_to_the_leave_year_it_falls_in(int y, int m, int d, int key)
    {
        April.KeyOf(new DateOnly(y, m, d)).Should().Be(key);
        LeaveYear.Calendar.KeyOf(new DateOnly(y, m, d)).Should().Be(y);
    }

    [Fact]
    public void A_leave_year_has_its_dates_and_a_name()
    {
        April.Start(2026).Should().Be(new DateOnly(2026, 4, 1));
        April.End(2026).Should().Be(new DateOnly(2027, 3, 31));
        April.Name(2026).Should().Be("2026-27");
        April.Name(2099).Should().Be("2099-00");
        LeaveYear.Calendar.Name(2026).Should().Be("2026");
        LeaveYear.Calendar.End(2026).Should().Be(new DateOnly(2026, 12, 31));
    }

    [Theory]
    [InlineData(2026, 3, 15, 0)]
    [InlineData(2026, 4, 1, 1)]
    [InlineData(2026, 12, 7, 9)]
    [InlineData(2027, 3, 31, 12)]
    [InlineData(2027, 6, 1, 12)]
    public void Monthly_credit_counts_months_from_the_start_of_the_leave_year(int y, int m, int d, int months)
    {
        April.MonthsCredited(2026, new DateOnly(y, m, d)).Should().Be(months);
        LeaveAccrual.MonthsCredited(2026, new DateOnly(y, m, d), April).Should().Be(months);
    }

    [Fact]
    public void The_calendar_year_credits_as_before()
    {
        var today = new DateOnly(2027, 3, 10);
        foreach (var year in new[] { 2026, 2027, 2028 })
            LeaveYear.Calendar.MonthsCredited(year, today).Should().Be(year < 2027 ? 12 : year > 2027 ? 0 : 3);
    }

    [Fact]
    public async Task A_company_follows_its_financial_year_only_when_it_chose_to()
    {
        var settings = new Mock<ICompanySettings>();
        var years = new Mock<IFinancialYearRepository>();
        var fy = FinancialYear.Create(5, "FY 2026-27", new DateOnly(2026, 7, 1), new DateOnly(2027, 6, 30), isCurrent: true);
        years.Setup(y => y.GetForCompanyAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new List<FinancialYear> { fy });
        years.Setup(y => y.GetForCompanyAsync(6, It.IsAny<CancellationToken>())).ReturnsAsync(new List<FinancialYear>());
        settings.Setup(s => s.GetAsync(It.IsAny<int>(), CompanySettingCatalog.LeaveFollowsFinancialYear, It.IsAny<CancellationToken>()))
            .ReturnsAsync((int company, CompanySetting _, CancellationToken _) => company == 4 ? 0m : 1m);

        var service = new LeaveYears(settings.Object, years.Object);
        (await service.ForCompanyAsync(4)).Should().Be(LeaveYear.Calendar);
        (await service.ForCompanyAsync(5)).Should().Be(new LeaveYear(7, true));
        (await service.ForCompanyAsync(6)).Should().Be(new LeaveYear(LeaveYears.UsualStartMonth, true));
    }
}
