using Workora.Domain.Entities;

namespace Workora.Application.Features.Overtime.Common;

/// <summary>
/// Who is looking at overtime and what they may do. HR (<c>overtime.manage</c>) sees and decides on everyone's;
/// a manager with <c>overtime.approve</c> on their direct reports'. Nobody decides on their own.
/// </summary>
public sealed record OvertimeReviewer(int? EmployeeId, bool IsHr, bool CanApprove)
{
    /// <summary>True when the request is visible to this reviewer.</summary>
    public bool CanSee(OvertimeRequest o) =>
        IsHr || o.EmployeeId == EmployeeId || (EmployeeId.HasValue && o.Employee?.ManagerId == EmployeeId);

    /// <summary>True when this reviewer may approve or reject the request now.</summary>
    public bool CanReview(OvertimeRequest o) =>
        o.IsPending && o.EmployeeId != EmployeeId
        && (IsHr || (CanApprove && EmployeeId.HasValue && o.Employee?.ManagerId == EmployeeId));
}
