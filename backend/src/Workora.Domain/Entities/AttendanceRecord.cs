using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a daily attendance log for an employee.
/// </summary>
public class AttendanceRecord : TenantAuditableEntity
{
    /// <summary>
    /// Foreign key identifier for the employee.
    /// </summary>
    public int EmployeeId { get; private set; }

    /// <summary>
    /// Navigation property to the employee.
    /// </summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>
    /// The date of attendance.
    /// </summary>
    public DateOnly AttendanceDate { get; private set; }

    /// <summary>
    /// Timestamp when check-in was registered.
    /// </summary>
    public DateTimeOffset? CheckInTime { get; private set; }

    /// <summary>
    /// Timestamp when check-out was registered.
    /// </summary>
    public DateTimeOffset? CheckOutTime { get; private set; }

    /// <summary>
    /// Computed status of the attendance record.
    /// </summary>
    public AttendanceStatus Status { get; private set; } = AttendanceStatus.Present;

    /// <summary>
    /// Total net hours worked.
    /// </summary>
    public decimal WorkingHours { get; private set; }

    /// <summary>
    /// Total overtime hours worked.
    /// </summary>
    public decimal OvertimeHours { get; private set; }

    /// <summary>
    /// Minutes after the shift start the person checked in, once past the grace period; 0 when on time or without a shift (FR-17.3).
    /// </summary>
    public int LateMinutes { get; private set; }

    /// <summary>Minutes before the shift end the person checked out; 0 when they stayed or without a shift (FR-17.3).</summary>
    public int EarlyExitMinutes { get; private set; }

    /// <summary>
    /// Optional foreign key to the shift assigned on that day.
    /// </summary>
    public int? ShiftId { get; private set; }

    /// <summary>
    /// Navigation property to the shift.
    /// </summary>
    public Shift? Shift { get; private set; }

    /// <summary>
    /// Optional notes or remarks.
    /// </summary>
    public string? Remarks { get; private set; }

    private readonly List<AttendanceCorrection> _corrections = new();
    /// <summary>
    /// Navigation collection of correction requests against this record.
    /// </summary>
    public IReadOnlyCollection<AttendanceCorrection> Corrections => _corrections.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private AttendanceRecord() { }

    /// <summary>
    /// Creates a new AttendanceRecord instance.
    /// </summary>
    public static AttendanceRecord Create(
        int employeeId,
        DateOnly attendanceDate,
        DateTimeOffset? checkInTime = null,
        DateTimeOffset? checkOutTime = null,
        AttendanceStatus status = AttendanceStatus.Present,
        decimal workingHours = 0,
        decimal overtimeHours = 0,
        int? shiftId = null,
        string? remarks = null)
    {
        return new AttendanceRecord
        {
            EmployeeId = employeeId,
            AttendanceDate = attendanceDate,
            CheckInTime = checkInTime?.ToUniversalTime(),
            CheckOutTime = checkOutTime?.ToUniversalTime(),
            Status = status,
            WorkingHours = workingHours,
            OvertimeHours = overtimeHours,
            ShiftId = shiftId,
            Remarks = remarks,
            IsActive = true
        };
    }

    /// <summary>
    /// Registers employee check-in.
    /// </summary>
    public void CheckIn(DateTimeOffset checkInTime, AttendanceStatus status = AttendanceStatus.Present)
    {
        CheckInTime = checkInTime.ToUniversalTime();
        Status = status;
    }

    /// <summary>
    /// Registers employee check-out and computes worked hours.
    /// </summary>
    public void CheckOut(DateTimeOffset checkOutTime, decimal expectedShiftHours = 8.0m)
    {
        CheckOutTime = checkOutTime.ToUniversalTime();
        if (CheckInTime.HasValue)
        {
            var duration = (decimal)(checkOutTime - CheckInTime.Value).TotalHours;
            WorkingHours = Math.Max(0, Math.Round(duration, 2));
            if (WorkingHours > expectedShiftHours)
            {
                OvertimeHours = Math.Round(WorkingHours - expectedShiftHours, 2);
            }
        }
    }

    /// <summary>
    /// Applies the shift's half-day and full-day thresholds to a day the employee checked in and out of: a day counted
    /// as present or late becomes a half day or absent when too few hours were worked. Returns the new status, or null
    /// when the day stands.
    /// </summary>
    public AttendanceStatus? ApplyDayThresholds(Shift? shift)
    {
        if (shift == null || !CheckInTime.HasValue || !CheckOutTime.HasValue || Status is not (AttendanceStatus.Present or AttendanceStatus.Late))
        {
            return null;
        }

        var status = shift.ShortDayStatus(WorkingHours);
        if (status.HasValue)
        {
            Status = status.Value;
        }

        return status;
    }

    /// <summary>
    /// Applies an approved correction to the attendance record.
    /// </summary>
    public void ApplyCorrection(DateTimeOffset? checkInTime, DateTimeOffset? checkOutTime, AttendanceStatus status, decimal expectedShiftHours = 8.0m)
    {
        CheckInTime = checkInTime?.ToUniversalTime();
        CheckOutTime = checkOutTime?.ToUniversalTime();
        Status = status;

        if (CheckInTime.HasValue && CheckOutTime.HasValue)
        {
            var duration = (decimal)(CheckOutTime.Value - CheckInTime.Value).TotalHours;
            WorkingHours = Math.Max(0, Math.Round(duration, 2));
            if (WorkingHours > expectedShiftHours)
            {
                OvertimeHours = Math.Round(WorkingHours - expectedShiftHours, 2);
            }
            else
            {
                OvertimeHours = 0;
            }
        }
        else
        {
            WorkingHours = 0;
            OvertimeHours = 0;
        }
    }

    /// <summary>
    /// Sets the late and early-exit minutes worked out against the shift.
    /// </summary>
    public void SetTiming(int lateMinutes, int earlyExitMinutes)
    {
        LateMinutes = Math.Max(0, lateMinutes);
        EarlyExitMinutes = Math.Max(0, earlyExitMinutes);
    }

    /// <summary>
    /// Links the record to the shift the employee worked on that day.
    /// </summary>
    public void SetShift(int? shiftId)
    {
        ShiftId = shiftId;
    }

    /// <summary>
    /// Replaces the remarks on the record.
    /// </summary>
    public void SetRemarks(string? remarks)
    {
        Remarks = remarks;
    }
}
