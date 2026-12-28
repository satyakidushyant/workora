using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.Handlers;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Attendance;

public class CorrectionApprovalTests
{
    private const int Company = 4;
    private const int Asha = 10;
    private const int Manager = 20;
    private const int Hr = 30;
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    private readonly Mock<IAttendanceRepository> _attendance = new();
    private readonly Mock<ICorrectionReviewerResolver> _reviewers = new();
    private readonly Mock<ITenantContext> _tenant = new();
    private readonly Mock<ICompanySettings> _settings = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly AttendanceCorrection _correction;

    public CorrectionApprovalTests()
    {
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { Company });
        _correction = Correction();
        _attendance.Setup(a => a.GetCorrectionByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(_correction);
        HrConfirms(false);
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

    private static AttendanceCorrection Correction()
    {
        var employee = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        Set(employee, "Id", Asha);
        Set(employee, "CompanyId", Company);
        Set(employee, "FirstName", "Asha");
        Set(employee, "LastName", "Rao");
        Set(employee, "ManagerId", Manager);

        var record = AttendanceRecord.Create(Asha, new DateOnly(2027, 3, 2), new DateTimeOffset(2027, 3, 2, 9, 0, 0, Ist), null, AttendanceStatus.Present);
        Set(record, "Employee", employee);
        var correction = AttendanceCorrection.Create(1, null, new DateTimeOffset(2027, 3, 2, 18, 0, 0, Ist), "Forgot to check out");
        Set(correction, "AttendanceRecord", record);
        return correction;
    }

    private void HrConfirms(bool on) =>
        _settings.Setup(s => s.GetAsync(Company, CompanySettingCatalog.CorrectionHrApproval, It.IsAny<CancellationToken>())).ReturnsAsync(on ? 1m : 0m);

    private void As(int? employeeId, bool hr, bool approve) =>
        _reviewers.Setup(r => r.ResolveAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new CorrectionReviewer(employeeId, hr, approve));

    private Task<Workora.Shared.Responses.ApiResponse<bool>> Approve() =>
        new ApproveAttendanceCorrectionCommandHandler(_attendance.Object, _reviewers.Object, _tenant.Object, _settings.Object, _notifier.Object, _unitOfWork.Object, new FakeEntityIdResolver())
            .Handle(new ApproveAttendanceCorrectionCommand(FakeEntityIdResolver.Uuid(7), " Seen the CCTV "), CancellationToken.None);

    private Task<Workora.Shared.Responses.ApiResponse<bool>> Reject() =>
        new RejectAttendanceCorrectionCommandHandler(_attendance.Object, _reviewers.Object, _tenant.Object, _notifier.Object, _unitOfWork.Object, new FakeEntityIdResolver())
            .Handle(new RejectAttendanceCorrectionCommand(FakeEntityIdResolver.Uuid(7), "No proof"), CancellationToken.None);

    [Fact]
    public async Task Without_the_hr_step_the_manager_approval_corrects_the_day()
    {
        As(Manager, hr: false, approve: true);

        var result = await Approve();

        result.IsSuccess.Should().BeTrue();
        _correction.Status.Should().Be(CorrectionStatus.Approved);
        _correction.ApproverRemarks.Should().Be("Seen the CCTV");
        _correction.AttendanceRecord.CheckOutTime.Should().NotBeNull();
        _notifier.Verify(n => n.NotifyAsync(It.Is<NotificationRecipients>(r => r.EmployeeIds.Contains(Asha)), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task With_the_hr_step_the_manager_approval_waits_for_hr_and_changes_nothing_yet()
    {
        HrConfirms(true);
        As(Manager, hr: false, approve: true);

        var result = await Approve();

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().Be(AttendanceMessages.CorrectionSentToHr);
        _correction.Status.Should().Be(CorrectionStatus.ManagerApproved);
        _correction.ManagerEmployeeId.Should().Be(Manager);
        _correction.ManagerRemarks.Should().Be("Seen the CCTV");
        _correction.IsOpen.Should().BeTrue();
        _correction.AttendanceRecord.CheckOutTime.Should().BeNull();
        _notifier.Verify(n => n.NotifyAsync(It.Is<NotificationRecipients>(r => r.Permission == "attendance.manage"), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Hr_then_approves_and_the_day_is_corrected()
    {
        HrConfirms(true);
        _correction.ApproveByManager(Manager);
        As(Hr, hr: true, approve: true);

        var result = await Approve();

        result.IsSuccess.Should().BeTrue();
        _correction.Status.Should().Be(CorrectionStatus.Approved);
        _correction.ApproverEmployeeId.Should().Be(Hr);
        _correction.AttendanceRecord.CheckOutTime.Should().NotBeNull();
    }

    [Fact]
    public async Task Hr_may_approve_a_pending_request_directly()
    {
        HrConfirms(true);
        As(null, hr: true, approve: false);

        (await Approve()).IsSuccess.Should().BeTrue();
        _correction.Status.Should().Be(CorrectionStatus.Approved);
    }

    [Fact]
    public async Task A_manager_cannot_decide_once_it_waits_for_hr()
    {
        _correction.ApproveByManager(Manager);
        As(Manager, hr: false, approve: true);

        (await Approve()).Message.Should().Be(AttendanceMessages.CorrectionActionNotAllowed);
        (await Reject()).Message.Should().Be(AttendanceMessages.CorrectionActionNotAllowed);
        _correction.Status.Should().Be(CorrectionStatus.ManagerApproved);
    }

    [Fact]
    public async Task Someone_else_with_approve_rights_who_is_not_the_manager_is_refused()
    {
        As(99, hr: false, approve: true);

        var result = await Approve();

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Be(AttendanceMessages.CorrectionActionNotAllowed);
        _correction.Status.Should().Be(CorrectionStatus.Pending);
    }

    [Fact]
    public async Task Nobody_decides_their_own_request()
    {
        As(Asha, hr: true, approve: true);

        (await Approve()).Message.Should().Be(CommonMessages.CannotReviewOwnRequest);
    }

    [Fact]
    public async Task Another_company_is_not_found()
    {
        _tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 99 });
        As(Hr, hr: true, approve: true);

        (await Approve()).Message.Should().Be(AttendanceMessages.CorrectionNotFound);
    }

    [Fact]
    public async Task Hr_can_reject_after_the_manager_approved()
    {
        _correction.ApproveByManager(Manager);
        As(Hr, hr: true, approve: false);

        var result = await Reject();

        result.IsSuccess.Should().BeTrue();
        _correction.Status.Should().Be(CorrectionStatus.Rejected);
        _correction.ApproverRemarks.Should().Be("No proof");
        _correction.AttendanceRecord.CheckOutTime.Should().BeNull();
    }

    [Fact]
    public void A_decided_request_cannot_be_decided_again()
    {
        _correction.Reject(Hr);

        _correction.Invoking(c => c.Approve(Hr)).Should().Throw<DomainException>();
        _correction.Invoking(c => c.ApproveByManager(Manager)).Should().Throw<DomainException>();
        _correction.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void The_queue_holds_direct_reports_for_managers_and_everything_open_for_hr()
    {
        new CorrectionReviewer(Manager, false, true).Queue().Should().Be(new CorrectionQueue(Manager, false, Manager));
        new CorrectionReviewer(Hr, true, false).Queue().Should().Be(new CorrectionQueue(null, true, Hr));
        new CorrectionReviewer(Manager, false, true).CanDecide(_correction).Should().BeTrue();
        new CorrectionReviewer(Manager, false, false).CanDecide(_correction).Should().BeFalse();
    }

    [Fact]
    public void The_hr_step_is_a_switch_that_starts_off()
    {
        var s = CompanySettingCatalog.CorrectionHrApproval;
        s.IsSwitch.Should().BeTrue();
        s.Default.Should().Be(0m);
        s.Allows(1m).Should().BeTrue();
        s.Allows(2m).Should().BeFalse();
        CompanySettingCatalog.All.Should().Contain(s);
    }
}
