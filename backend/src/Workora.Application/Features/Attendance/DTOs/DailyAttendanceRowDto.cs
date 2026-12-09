using Workora.Domain.Enums;

namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// One employee's attendance on one day, for the daily register. <see cref="Status"/> is null when nothing is recorded.
/// </summary>
public class DailyAttendanceRowDto
{
    /// <summary>Employee id.</summary>
    public int EmployeeId { get; set; }

    /// <summary>Employee uuid, used in links.</summary>
    public Guid EmployeeUuid { get; set; }

    /// <summary>Employee code.</summary>
    public string EmployeeCode { get; set; } = string.Empty;

    /// <summary>Employee full name.</summary>
    public string EmployeeName { get; set; } = string.Empty;

    /// <summary>Department name.</summary>
    public string? DepartmentName { get; set; }

    /// <summary>Shift worked or scheduled that day.</summary>
    public string? ShiftName { get; set; }

    /// <summary>Attendance record id, when one exists.</summary>
    public int? RecordId { get; set; }

    /// <summary>Check-in time.</summary>
    public DateTimeOffset? CheckInTime { get; set; }

    /// <summary>Check-out time.</summary>
    public DateTimeOffset? CheckOutTime { get; set; }

    /// <summary>Hours worked.</summary>
    public decimal WorkingHours { get; set; }

    /// <summary>Overtime hours.</summary>
    public decimal OvertimeHours { get; set; }

    /// <summary>Minutes late past the shift's grace period (FR-17.3).</summary>
    public int LateMinutes { get; set; }

    /// <summary>Minutes before the shift end the person left (FR-17.3).</summary>
    public int EarlyExitMinutes { get; set; }

    /// <summary>How the check-in was made.</summary>
    public PunchMethod? CheckInMethod { get; set; }

    /// <summary>How the check-out was made.</summary>
    public PunchMethod? CheckOutMethod { get; set; }

    /// <summary>Where the employee checked in, when the company records locations.</summary>
    public decimal? CheckInLatitude { get; set; }

    /// <summary>Where the employee checked in.</summary>
    public decimal? CheckInLongitude { get; set; }

    /// <summary>Metres from the branch at check-in.</summary>
    public int? CheckInDistanceMeters { get; set; }

    /// <summary>Where the employee checked out.</summary>
    public decimal? CheckOutLatitude { get; set; }

    /// <summary>Where the employee checked out.</summary>
    public decimal? CheckOutLongitude { get; set; }

    /// <summary>Metres from the branch at check-out.</summary>
    public int? CheckOutDistanceMeters { get; set; }

    /// <summary>Whether a selfie was taken with the check-in.</summary>
    public bool HasCheckInSelfie { get; set; }

    /// <summary>Whether a selfie was taken with the check-out.</summary>
    public bool HasCheckOutSelfie { get; set; }

    /// <summary>Recorded status, or null when not marked.</summary>
    public AttendanceStatus? Status { get; set; }

    /// <summary>Remarks on the record.</summary>
    public string? Remarks { get; set; }
}
