using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>One of an employee's own leave requests, for the dashboard.</summary>
/// <param name="Id">The request id.</param>
/// <param name="Uuid">The request uuid.</param>
/// <param name="LeaveTypeCode">The leave type code.</param>
/// <param name="LeaveTypeName">The leave type name.</param>
/// <param name="FromDate">First day.</param>
/// <param name="ToDate">Last day.</param>
/// <param name="Days">Days counted.</param>
/// <param name="Status">Where the request is.</param>
public sealed record RecentLeaveRow(int Id, Guid Uuid, string LeaveTypeCode, string LeaveTypeName, DateOnly FromDate, DateOnly ToDate, decimal Days,
    LeaveRequestStatus Status);
