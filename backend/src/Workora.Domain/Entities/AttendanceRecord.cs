using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;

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

    /// <summary>How the check-in time was made; null when there is none or it predates this record keeping.</summary>
    public PunchMethod? CheckInMethod { get; private set; }

    /// <summary>Where the employee checked in, when their company records locations.</summary>
    public decimal? CheckInLatitude { get; private set; }

    /// <summary>Where the employee checked in, when their company records locations.</summary>
    public decimal? CheckInLongitude { get; private set; }

    /// <summary>How exact the check-in location was, in metres, as the browser reported.</summary>
    public int? CheckInAccuracyMeters { get; private set; }

    /// <summary>Metres from the branch at check-in, when the branch has a place set.</summary>
    public int? CheckInDistanceMeters { get; private set; }

    /// <summary>Stored file of the check-in selfie.</summary>
    public string? CheckInSelfieKey { get; private set; }

    /// <summary>Content type of the check-in selfie.</summary>
    public string? CheckInSelfieType { get; private set; }

    /// <summary>The QR point scanned to check in, when the check-in was a QR scan.</summary>
    public int? CheckInQrPointId { get; private set; }

    /// <summary>How the check-out time was made.</summary>
    public PunchMethod? CheckOutMethod { get; private set; }

    /// <summary>Where the employee checked out.</summary>
    public decimal? CheckOutLatitude { get; private set; }

    /// <summary>Where the employee checked out.</summary>
    public decimal? CheckOutLongitude { get; private set; }

    /// <summary>How exact the check-out location was, in metres.</summary>
    public int? CheckOutAccuracyMeters { get; private set; }

    /// <summary>Metres from the branch at check-out.</summary>
    public int? CheckOutDistanceMeters { get; private set; }

    /// <summary>Stored file of the check-out selfie.</summary>
    public string? CheckOutSelfieKey { get; private set; }

    /// <summary>Content type of the check-out selfie.</summary>
    public string? CheckOutSelfieType { get; private set; }

    /// <summary>The QR point scanned to check out, when the check-out was a QR scan.</summary>
    public int? CheckOutQrPointId { get; private set; }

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
    /// <remarks>
    /// A time that changes is recorded as made by <paramref name="method"/> and loses the location and selfie of the punch it replaces;
    /// a time that stays keeps them.
    /// </remarks>
    public void ApplyCorrection(DateTimeOffset? checkInTime, DateTimeOffset? checkOutTime, AttendanceStatus status, decimal expectedShiftHours = 8.0m,
        PunchMethod method = PunchMethod.Manual)
    {
        var newIn = checkInTime?.ToUniversalTime();
        var newOut = checkOutTime?.ToUniversalTime();
        if (newIn != CheckInTime)
        {
            CaptureCheckIn(newIn.HasValue ? new PunchCapture(method) : null);
        }

        if (newOut != CheckOutTime)
        {
            CaptureCheckOut(newOut.HasValue ? new PunchCapture(method) : null);
        }

        CheckInTime = newIn;
        CheckOutTime = newOut;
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

    /// <summary>Records how the check-in was made, where, with which selfie and at which QR point; null clears it.</summary>
    public void CaptureCheckIn(PunchCapture? capture)
    {
        CheckInMethod = capture?.Method;
        CheckInLatitude = capture?.Latitude;
        CheckInLongitude = capture?.Longitude;
        CheckInAccuracyMeters = capture?.AccuracyMeters;
        CheckInDistanceMeters = capture?.DistanceMeters;
        CheckInSelfieKey = capture?.SelfieKey;
        CheckInSelfieType = capture?.SelfieType;
        CheckInQrPointId = capture?.QrPointId;
    }

    /// <summary>Records how the check-out was made, where, with which selfie and at which QR point; null clears it.</summary>
    public void CaptureCheckOut(PunchCapture? capture)
    {
        CheckOutMethod = capture?.Method;
        CheckOutLatitude = capture?.Latitude;
        CheckOutLongitude = capture?.Longitude;
        CheckOutAccuracyMeters = capture?.AccuracyMeters;
        CheckOutDistanceMeters = capture?.DistanceMeters;
        CheckOutSelfieKey = capture?.SelfieKey;
        CheckOutSelfieType = capture?.SelfieType;
        CheckOutQrPointId = capture?.QrPointId;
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
