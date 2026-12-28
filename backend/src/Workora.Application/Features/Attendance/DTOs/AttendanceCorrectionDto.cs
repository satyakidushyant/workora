using Workora.Domain.Enums;

namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// Data transfer object for an attendance correction request.
/// </summary>
public class AttendanceCorrectionDto
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public int AttendanceRecordId { get; set; }
    public Guid EmployeeId { get; set; }
    public string? EmployeeName { get; set; }
    public string? EmployeeCode { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public DateTimeOffset? OriginalCheckInTime { get; set; }
    public DateTimeOffset? OriginalCheckOutTime { get; set; }
    public DateTimeOffset? RequestedCheckInTime { get; set; }
    public DateTimeOffset? RequestedCheckOutTime { get; set; }
    public string Reason { get; set; } = string.Empty;
    public CorrectionStatus Status { get; set; }
    public Guid? ApproverEmployeeId { get; set; }
    public string? ApproverRemarks { get; set; }

    /// <summary>The manager who approved first, when HR confirms corrections.</summary>
    public Guid? ManagerEmployeeId { get; set; }

    /// <summary>When the manager approved, when HR confirms corrections.</summary>
    public DateTimeOffset? ManagerApprovedAt { get; set; }

    /// <summary>The manager's note, when HR confirms corrections.</summary>
    public string? ManagerRemarks { get; set; }

    /// <summary>Whether the caller can approve or reject the request now.</summary>
    public bool CanDecide { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
