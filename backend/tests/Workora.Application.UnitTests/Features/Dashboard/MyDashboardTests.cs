using System.Runtime.CompilerServices;
using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Features.Dashboard.Handlers;
using Workora.Application.Features.Dashboard.Queries;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Dashboard;

/// <summary>The employee dashboard (FR-AC.11).</summary>
public class MyDashboardTests
{
    private static Employee Me(int id)
    {
        var e = (Employee)RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        typeof(Employee).GetProperty("Id")!.SetValue(e, id);
        return e;
    }

    [Fact]
    public async Task Shows_only_the_callers_own_payslip_and_requests()
    {
        var self = new Mock<ISelfServiceEmployeeResolver>();
        self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((Me(7), (string?)null));
        var analytics = new Mock<IAnalyticsRepository>();
        analytics.Setup(a => a.GetEmployeeDashboardAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(new EmployeeDashboardData(
            new LatestPayslipData(FakeEntityIdResolver.Uuid(31), 2026, 11, 60000m, 7200m, 52800m, PaymentStatus.Paid), 1, 0, 1, 0, 2, 0));

        var r = await new GetMyDashboardQueryHandler(analytics.Object, self.Object).Handle(new GetMyDashboardQuery(), CancellationToken.None);

        r.IsSuccess.Should().BeTrue();
        var p = r.Data!.LatestPayslip!;
        (p.Id, p.Year, p.Month, p.GrossPay, p.Deductions, p.NetPay, p.PaymentStatus).Should().Be((FakeEntityIdResolver.Uuid(31), 2026, 11, 60000m, 7200m, 52800m, PaymentStatus.Paid));
        r.Data.Pending.Should().Match<Workora.Application.Features.Dashboard.DTOs.PendingApprovalsDto>(x =>
            x.Leave == 1 && x.Loans == 1 && x.Corrections == 2 && x.Total == 4);
        analytics.Verify(a => a.GetEmployeeDashboardAsync(It.Is<int>(id => id != 7), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task No_payslip_yet_is_shown_as_none()
    {
        var self = new Mock<ISelfServiceEmployeeResolver>();
        self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync((Me(3), (string?)null));
        var analytics = new Mock<IAnalyticsRepository>();
        analytics.Setup(a => a.GetEmployeeDashboardAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(new EmployeeDashboardData(null, 0, 0, 0, 0, 0, 0));

        var r = await new GetMyDashboardQueryHandler(analytics.Object, self.Object).Handle(new GetMyDashboardQuery(), CancellationToken.None);

        r.Data!.LatestPayslip.Should().BeNull();
        r.Data.Pending.Total.Should().Be(0);
    }

    [Fact]
    public async Task A_user_without_an_employee_profile_is_told_so()
    {
        var self = new Mock<ISelfServiceEmployeeResolver>();
        self.Setup(s => s.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(((Employee?)null, "Your account is not linked to an employee."));
        var analytics = new Mock<IAnalyticsRepository>();

        var r = await new GetMyDashboardQueryHandler(analytics.Object, self.Object).Handle(new GetMyDashboardQuery(), CancellationToken.None);

        r.IsSuccess.Should().BeFalse();
        r.Message.Should().Be("Your account is not linked to an employee.");
        analytics.VerifyNoOtherCalls();
    }
}
