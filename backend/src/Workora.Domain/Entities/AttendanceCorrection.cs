using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents an employee's request to amend an attendance record.
/// </summary>
public class AttendanceCorrection : TenantAuditableEntity
{
    /// <summary>
    /// Foreign key identifier for the parent attendance record.
    /// </summary>
    public int AttendanceRecordId { get; private set; }

    /// <summary>
    /// Navigation property to the attendance record.
    /// </summary>
    public AttendanceRecord AttendanceRecord { get; private set; } = null!;

    /// <summary>
    /// The requested amended check-in timestamp.
    /// </summary>
    public DateTimeOffset? RequestedCheckInTime { get; private set; }

    /// <summary>
    /// The requested amended check-out timestamp.
    /// </summary>
    public DateTimeOffset? RequestedCheckOutTime { get; private set; }

    /// <summary>
    /// Reason provided by the employee for the discrepancy.
    /// </summary>
    public string Reason { get; private set; } = null!;

    /// <summary>
    /// Approval status of the correction.
    /// </summary>
    public CorrectionStatus Status { get; private set; } = CorrectionStatus.Pending;

    /// <summary>
    /// Optional foreign key to the reviewing manager / employee.
    /// </summary>
    public int? ApproverEmployeeId { get; private set; }

    /// <summary>
    /// Comments provided upon approval or rejection.
    /// </summary>
    public string? ApproverRemarks { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    /// <summary>
    /// The manager who approved first, when HR confirms corrections.
    /// </summary>
    public int? ManagerEmployeeId { get; private set; }

    /// <summary>
    /// When the manager approved, when HR confirms corrections.
    /// </summary>
    public DateTimeOffset? ManagerApprovedAt { get; private set; }

    /// <summary>
    /// The manager's note, when HR confirms corrections.
    /// </summary>
    public string? ManagerRemarks { get; private set; }

    /// <summary>
    /// Whether the request still waits for a decision (pending, or approved by the manager and waiting for HR).
    /// </summary>
    public bool IsOpen => Status is CorrectionStatus.Pending or CorrectionStatus.ManagerApproved;

    private AttendanceCorrection() { }

    /// <summary>
    /// Creates a new AttendanceCorrection request instance.
    /// </summary>
    public static AttendanceCorrection Create(
        int attendanceRecordId,
        DateTimeOffset? requestedCheckInTime,
        DateTimeOffset? requestedCheckOutTime,
        string reason)
    {
        return new AttendanceCorrection
        {
            AttendanceRecordId = attendanceRecordId,
            RequestedCheckInTime = requestedCheckInTime?.ToUniversalTime(),
            RequestedCheckOutTime = requestedCheckOutTime?.ToUniversalTime(),
            Reason = reason,
            Status = CorrectionStatus.Pending,
            IsActive = true
        };
    }

    /// <summary>
    /// Approves the correction request.
    /// </summary>
    /// <summary>
    /// The manager approves a pending request; the attendance changes only when HR approves too.
    /// </summary>
    public void ApproveByManager(int managerEmployeeId, string? remarks = null)
    {
        if (Status != CorrectionStatus.Pending)
            throw new DomainException(AttendanceMessages.ThisRequestHasAlreadyBeenDecided);

        Status = CorrectionStatus.ManagerApproved;
        ManagerEmployeeId = managerEmployeeId;
        ManagerApprovedAt = DateTimeOffset.UtcNow;
        ManagerRemarks = remarks;
    }

    public void Approve(int? approverEmployeeId, string? remarks = null)
    {
        if (!IsOpen)
            throw new DomainException(AttendanceMessages.ThisRequestHasAlreadyBeenDecided);

        Status = CorrectionStatus.Approved;
        ApproverEmployeeId = approverEmployeeId;
        ApproverRemarks = remarks;
    }

    /// <summary>
    /// The employee withdraws the request while it still waits for a decision (FR-APPR.3).
    /// </summary>
    public void Withdraw()
    {
        if (!IsOpen)
            throw new DomainException(AttendanceMessages.OnlyPendingCorrectionCanBeWithdrawn);

        Status = CorrectionStatus.Withdrawn;
    }

    /// <summary>
    /// Rejects the correction request.
    /// </summary>
    public void Reject(int? approverEmployeeId, string? remarks = null)
    {
        if (!IsOpen)
            throw new DomainException(AttendanceMessages.ThisRequestHasAlreadyBeenDecided);

        Status = CorrectionStatus.Rejected;
        ApproverEmployeeId = approverEmployeeId;
        ApproverRemarks = remarks;
    }
}
