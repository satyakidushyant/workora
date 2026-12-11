using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>One of the caller's own leave requests.</summary>
/// <param name="Id">The request id (as the leave module uses it in links).</param>
/// <param name="Uuid">The request uuid.</param>
/// <param name="LeaveTypeCode">The leave type code.</param>
/// <param name="LeaveTypeName">The leave type name.</param>
/// <param name="FromDate">First day.</param>
/// <param name="ToDate">Last day.</param>
/// <param name="Days">Days counted.</param>
/// <param name="Status">Where the request is (as the leave module sends it).</param>
public sealed record RecentLeaveDto(int Id, Guid Uuid, string LeaveTypeCode, string LeaveTypeName, DateOnly FromDate, DateOnly ToDate, decimal Days,
    LeaveRequestStatus Status)
{
    /// <summary>Maps a row.</summary>
    /// <param name="r">The row.</param>
    /// <returns>The DTO.</returns>
    public static RecentLeaveDto From(RecentLeaveRow r) => new(r.Id, r.Uuid, r.LeaveTypeCode, r.LeaveTypeName, r.FromDate, r.ToDate, r.Days, r.Status);
}
