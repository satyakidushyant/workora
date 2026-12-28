using FluentAssertions;
using Moq;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Payroll;

public class PayrollApprovalNoticesTests
{
    private readonly Mock<IPayrollApprovalRepository> _approvals = new();
    private readonly List<(NotificationRecipients To, NotificationContent Content)> _sent = new();
    private readonly PayrollApprovalNotices _notices;

    public PayrollApprovalNoticesTests()
    {
        var notifier = new Mock<INotifier>();
        notifier.Setup(n => n.NotifyAsync(It.IsAny<NotificationRecipients>(), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRecipients, NotificationContent, CancellationToken>((to, c, _) => _sent.Add((to, c)))
            .Returns(Task.CompletedTask);
        _notices = new PayrollApprovalNotices(_approvals.Object, notifier.Object);
    }

    private void Levels(params PayrollApprovalLevel[] levels) =>
        _approvals.Setup(a => a.LevelsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(levels.ToList());

    private static PayrollRun Calculated(int id = 42, bool withPayslips = true)
    {
        var run = PayrollRun.Create(1, 11, 2026);
        run.Id = id;
        run.SetPayslips(withPayslips ? [Payslip.Create(0, 7, "E1", "Asha", 100m, 10m, 90m, [])] : []);
        return run;
    }

    [Fact]
    public async Task With_levels_the_first_levels_role_is_told()
    {
        Levels(PayrollApprovalLevel.Create(1, 2, "Finance", 20), PayrollApprovalLevel.Create(1, 1, "HR", 10));

        var run = Calculated();
        await _notices.RunCalculatedAsync(run, CancellationToken.None);

        var (to, content) = _sent.Should().ContainSingle().Subject;
        to.RoleId.Should().Be(10);
        to.Permission.Should().Be(PolicyNames.Payroll.Approve);
        to.CompanyId.Should().Be(1);
        content.Title.Should().Be(PayrollApprovalMessages.WaitingTitle);
        content.Message.Should().Be("Payroll for November 2026 is waiting for HR to approve it.");
        content.ActionUrl.Should().Be($"/app/payroll/runs/{run.Uuid}");
    }

    [Fact]
    public async Task Without_levels_everyone_who_may_approve_is_told()
    {
        Levels();

        await _notices.RunCalculatedAsync(Calculated(), CancellationToken.None);

        var (to, content) = _sent.Should().ContainSingle().Subject;
        to.RoleId.Should().BeNull();
        to.Permission.Should().Be(PolicyNames.Payroll.Approve);
        to.EmployeeIds.Should().BeEmpty();
        content.Message.Should().Be("Payroll for November 2026 is calculated and waiting for approval.");
    }

    [Fact]
    public async Task A_run_without_payslips_an_id_or_that_is_not_calculated_tells_nobody()
    {
        Levels();
        await _notices.RunCalculatedAsync(Calculated(withPayslips: false), CancellationToken.None);
        await _notices.RunCalculatedAsync(Calculated(id: 0), CancellationToken.None);
        var approved = Calculated();
        approved.Approve(5);
        await _notices.RunCalculatedAsync(approved, CancellationToken.None);

        _sent.Should().BeEmpty();
    }

    [Fact]
    public async Task The_next_level_is_told_by_its_role()
    {
        await _notices.LevelWaitingAsync(Calculated(), PayrollApprovalLevel.Create(1, 3, "Leadership", 30), CancellationToken.None);

        var (to, content) = _sent.Should().ContainSingle().Subject;
        to.RoleId.Should().Be(30);
        content.Message.Should().Contain("Leadership");
    }
}
