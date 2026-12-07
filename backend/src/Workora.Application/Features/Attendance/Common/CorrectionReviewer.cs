using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Attendance.Common;

/// <summary>
/// Who is deciding a correction: the employee's direct manager (with <c>attendance.approve</c>) decides pending requests,
/// HR (with <c>attendance.manage</c>) decides any open request. Nobody decides their own.
/// </summary>
/// <param name="EmployeeId">The reviewer's employee id, if they have one.</param>
/// <param name="IsHr">Whether the reviewer holds <c>attendance.manage</c>.</param>
/// <param name="CanApprove">Whether the reviewer holds <c>attendance.approve</c>.</param>
public sealed record CorrectionReviewer(int? EmployeeId, bool IsHr, bool CanApprove)
{
    /// <summary>Whether the reviewer is the direct manager of the correction's employee and may approve for them.</summary>
    public bool IsManagerOf(AttendanceCorrection correction) =>
        CanApprove && EmployeeId.HasValue && correction.AttendanceRecord?.Employee?.ManagerId == EmployeeId;

    /// <summary>Whether the reviewer may approve or reject the correction now (both are allowed at the same steps).</summary>
    public bool CanDecide(AttendanceCorrection correction)
    {
        if (!correction.IsOpen || (EmployeeId.HasValue && correction.AttendanceRecord?.EmployeeId == EmployeeId))
        {
            return false;
        }

        return IsHr || (correction.Status == CorrectionStatus.Pending && IsManagerOf(correction));
    }

    /// <summary>The corrections this reviewer can act on.</summary>
    public CorrectionQueue Queue() => new(CanApprove ? EmployeeId : null, IsHr, EmployeeId);
}
