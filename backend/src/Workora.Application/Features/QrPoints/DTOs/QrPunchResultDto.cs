using System.Text.Json;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Enums;

namespace Workora.Application.Features.QrPoints.DTOs;

/// <summary>What a QR scan did.</summary>
/// <param name="Action">"checkIn", "checkOut" or "none" (a repeat scan within the minimum gap).</param>
/// <param name="Record">The employee's attendance record for the day.</param>
/// <param name="PointName">The point scanned.</param>
public sealed record QrPunchResultDto(string Action, AttendanceRecordDto Record, string PointName)
{
    /// <summary>Builds the result.</summary>
    /// <param name="action">What happened.</param>
    /// <param name="record">The attendance record.</param>
    /// <param name="pointName">The point scanned.</param>
    /// <returns>The DTO.</returns>
    public static QrPunchResultDto From(QrPunchAction action, AttendanceRecordDto record, string pointName) =>
        new(JsonNamingPolicy.CamelCase.ConvertName(action.ToString()), record, pointName);
}
