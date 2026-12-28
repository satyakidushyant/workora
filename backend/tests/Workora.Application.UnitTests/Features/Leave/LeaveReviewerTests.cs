using System.Reflection;
using System.Runtime.CompilerServices;
using AutoMapper;
using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.Handlers;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.UnitTests.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Leave;

/// <summary>Managers decide on their direct reports' leave only; HR on everyone's; nobody on their own (FR-22.2).</summary>
public class LeaveReviewerTests
{
    private const int Asha = 10;
    private const int Manager = 20;
    private const int OtherManager = 21;
    private const int Hr = 30;

    private readonly Mock<ILeaveRequestRepository> _requests = new();
    private readonly Mock<IEmployeeRepository> _employees = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ICurrentUserService> _me = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    [Theory]
    [InlineData(Manager, false, true, LeaveRequestStatus.PendingManagerApproval, true)]
    [InlineData(OtherManager, false, true, LeaveRequestStatus.PendingManagerApproval, false)]
    [InlineData(Manager, false, false, LeaveRequestStatus.PendingManagerApproval, false)] // lacks leave.approve
    [InlineData(Manager, false, true, LeaveRequestStatus.PendingHrApproval, false)]
    [InlineData(Hr, true, true, LeaveRequestStatus.PendingManagerApproval, true)]
    [InlineData(Hr, true, true, LeaveRequestStatus.PendingHrApproval, true)]
    [InlineData(null, true, true, LeaveRequestStatus.PendingHrApproval, true)] // HR account without an employee record
    [InlineData(null, false, true, LeaveRequestStatus.PendingManagerApproval, false)]
    [InlineData(Asha, true, true, LeaveRequestStatus.PendingManagerApproval, false)] // own
    [InlineData(Hr, true, true, LeaveRequestStatus.Approved, false)]
    public void Who_can_decide(int? employeeId, bool hr, bool approve, LeaveRequestStatus status, bool expected)
    {
        new LeaveReviewer(employeeId, hr, approve).CanDecide(Request(status, Manager)).Should().Be(expected);
    }

    [Fact]
    public void Someone_without_a_manager_is_left_to_hr()
    {
        var request = Request(LeaveRequestStatus.PendingManagerApproval, null);
        new LeaveReviewer(null, false, true).CanDecide(request).Should().BeFalse();
        new LeaveReviewer(Manager, false, true).CanDecide(request).Should().BeFalse();
        new LeaveReviewer(Hr, true, true).CanDecide(request).Should().BeTrue();
    }

    [Fact]
    public async Task Another_teams_manager_can_neither_approve_reject_nor_cancel()
    {
        var request = Request(LeaveRequestStatus.PendingManagerApproval, Manager);
        SignIn(OtherManager, PolicyNames.Leave.Approve);

        (await Approve()).Should().Be(LeaveMessages.OnlyTheirManagerOrHr);
        (await Reject()).Should().Be(LeaveMessages.OnlyTheirManagerOrHr);
        (await Cancel()).Should().Be(LeaveMessages.YouCanOnlyCancelYourOwn);
        request.Status.Should().Be(LeaveRequestStatus.PendingManagerApproval);
        request.Approvals.Should().BeEmpty();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task The_manager_cannot_take_the_hr_step_too()
    {
        var request = Request(LeaveRequestStatus.PendingHrApproval, Manager);
        SignIn(Manager, PolicyNames.Leave.Approve);

        (await Approve()).Should().Be(LeaveMessages.OnlyHrCanDecideNow);
        (await Reject()).Should().Be(LeaveMessages.OnlyHrCanDecideNow);
        request.Status.Should().Be(LeaveRequestStatus.PendingHrApproval);
    }

    private async Task<string?> Approve() =>
        (await new ApproveLeaveCommandHandler(_requests.Object, Mock.Of<ILeaveBalanceRepository>(), Mock.Of<ILeaveYears>(), _employees.Object, _users.Object,
            _me.Object, _unitOfWork.Object, Mock.Of<INotifier>(), Mock.Of<IMapper>(), new FakeEntityIdResolver())
            .Handle(new ApproveLeaveCommand(FakeEntityIdResolver.Uuid(7), null), CancellationToken.None)).Message;

    private async Task<string?> Reject() =>
        (await new RejectLeaveCommandHandler(_requests.Object, Mock.Of<ILeaveBalanceRepository>(), Mock.Of<ILeaveYears>(), _employees.Object, _users.Object,
            _me.Object, _unitOfWork.Object, Mock.Of<INotifier>(), Mock.Of<IMapper>(), new FakeEntityIdResolver())
            .Handle(new RejectLeaveCommand(FakeEntityIdResolver.Uuid(7), "Busy week"), CancellationToken.None)).Message;

    private async Task<string?> Cancel() =>
        (await new CancelLeaveCommandHandler(_requests.Object, Mock.Of<ILeaveBalanceRepository>(), Mock.Of<ILeaveYears>(), _employees.Object, _users.Object,
            _me.Object, _unitOfWork.Object, Mock.Of<IMapper>(), new FakeEntityIdResolver())
            .Handle(new CancelLeaveCommand(FakeEntityIdResolver.Uuid(7)), CancellationToken.None)).Message;

    private void SignIn(int employeeId, params string[] permissions)
    {
        var uuid = Guid.NewGuid();
        var user = New<User>();
        Set(user, "Id", 500);
        _me.Setup(m => m.UserId).Returns(uuid);
        _me.Setup(m => m.HasPermission(It.IsAny<string>())).Returns((string p) => permissions.Contains(p));
        _users.Setup(u => u.GetByUuidAsync(uuid, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _employees.Setup(e => e.GetByUserIdAsync(500, It.IsAny<CancellationToken>())).ReturnsAsync(Person(employeeId, null));
    }

    private LeaveRequest Request(LeaveRequestStatus status, int? managerId)
    {
        var request = LeaveRequest.Create(Asha, 1, new DateOnly(2027, 3, 2), new DateOnly(2027, 3, 2), 1, "Family function");
        Set(request, "Status", status);
        Set(request, "Employee", Person(Asha, managerId));
        _requests.Setup(r => r.GetWithDetailsAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        return request;
    }

    private static Employee Person(int id, int? managerId)
    {
        var employee = New<Employee>();
        Set(employee, "Id", id);
        Set(employee, "ManagerId", managerId);
        return employee;
    }

    private static T New<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static void Set(object target, string name, object? value)
    {
        for (var type = target.GetType(); type != null; type = type.BaseType)
        {
            var property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (property != null) { property.SetValue(target, value); return; }
        }
    }
}
