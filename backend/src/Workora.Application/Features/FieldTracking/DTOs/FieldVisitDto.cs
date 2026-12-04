using Workora.Domain.Entities;

namespace Workora.Application.Features.FieldTracking.DTOs;

/// <summary>A client visit.</summary>
public sealed record FieldVisitDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    string EmployeeCode,
    string ClientName,
    string Purpose,
    string? Address,
    DateTimeOffset CheckInAt,
    decimal CheckInLatitude,
    decimal CheckInLongitude,
    DateTimeOffset? CheckOutAt,
    decimal? CheckOutLatitude,
    decimal? CheckOutLongitude,
    decimal Km,
    string? Notes,
    bool IsOpen)
{
    /// <summary>Maps a visit loaded with its employee.</summary>
    public static FieldVisitDto From(FieldVisit v) => new(
        v.Id, v.EmployeeId,
        v.Employee != null ? $"{v.Employee.FirstName} {v.Employee.LastName}".Trim() : string.Empty,
        v.Employee?.EmployeeCode ?? string.Empty,
        v.ClientName, v.VisitPurpose, string.IsNullOrEmpty(v.CheckInAddress) ? null : v.CheckInAddress,
        v.CheckInTime, v.CheckInLatitude, v.CheckInLongitude, v.CheckOutTime, v.CheckOutLatitude, v.CheckOutLongitude,
        v.DistanceTraveledKm, v.MeetingNotes, v.IsOpen);
}
