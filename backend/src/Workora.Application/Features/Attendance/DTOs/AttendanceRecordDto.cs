using Workora.Domain.Enums;

namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// Data transfer object for daily attendance record.
/// </summary>
public class AttendanceRecordDto
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public Guid EmployeeId { get; set; }
    public string? EmployeeName { get; set; }
    public string? EmployeeCode { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public DateTimeOffset? CheckInTime { get; set; }
    public DateTimeOffset? CheckOutTime { get; set; }
    public AttendanceStatus Status { get; set; }
    public decimal WorkingHours { get; set; }
    public decimal OvertimeHours { get; set; }
    public int LateMinutes { get; set; }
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

    /// <summary>The QR point scanned to check in, when the check-in method is Qr.</summary>
    public int? CheckInQrPointId { get; set; }

    /// <summary>The QR point scanned to check out, when the check-out method is Qr.</summary>
    public int? CheckOutQrPointId { get; set; }
    public Guid? ShiftId { get; set; }
    public string? ShiftName { get; set; }
    public string? Remarks { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
