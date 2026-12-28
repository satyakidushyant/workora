using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// Who is deciding on leave: HR (<c>leave.manage</c>) decides on everyone's, at both steps; a manager with
/// <c>leave.approve</c> only on their direct reports' and only at the manager step. Nobody decides on their own.
/// </summary>
/// <param name="EmployeeId">The reviewer's employee id, if they have one.</param>
/// <param name="IsHr">Whether the reviewer holds <c>leave.manage</c>.</param>
/// <param name="CanApprove">Whether the reviewer holds <c>leave.approve</c>.</param>
public sealed record LeaveReviewer(int? EmployeeId, bool IsHr, bool CanApprove)
{
    /// <summary>The signed-in user as a reviewer.</summary>
    public static async Task<LeaveReviewer> ResolveAsync(ICurrentUserService currentUser, IUserRepository users,
        IEmployeeRepository employees, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(currentUser, users, employees, cancellationToken);
        return new LeaveReviewer(employee?.Id, currentUser.HasPermission(PolicyNames.Leave.Manage),
            currentUser.HasPermission(PolicyNames.Leave.Approve));
    }

    /// <summary>Whether the request is the reviewer's own.</summary>
    public bool IsOwn(LeaveRequest request) => EmployeeId.HasValue && request.EmployeeId == EmployeeId;

    /// <summary>Whether the reviewer is the direct manager of the request's employee and may approve for them.</summary>
    public bool IsManagerOf(LeaveRequest request) =>
        CanApprove && EmployeeId.HasValue && request.Employee?.ManagerId == EmployeeId;

    /// <summary>Whether the reviewer may approve or reject the request now.</summary>
    public bool CanDecide(LeaveRequest request) => !IsOwn(request) && request.Status switch
    {
        LeaveRequestStatus.PendingManagerApproval => IsHr || IsManagerOf(request),
        LeaveRequestStatus.PendingHrApproval => IsHr,
        _ => false
    };

    /// <summary>Whether the reviewer may cancel leave of this employee on their behalf.</summary>
    public bool CanCancelFor(LeaveRequest request) => IsHr || IsManagerOf(request);
}
