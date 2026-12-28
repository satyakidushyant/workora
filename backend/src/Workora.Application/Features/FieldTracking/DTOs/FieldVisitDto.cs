using Workora.Domain.Entities;

namespace Workora.Application.Features.FieldTracking.DTOs;

/// <summary>A client visit.</summary>
public sealed record FieldVisitDto(
    Guid Id,
    Guid EmployeeId,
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
    bool IsOpen,
    IReadOnlyList<FieldVisitFileDto> Files)
{
    /// <summary>Maps a visit loaded with its employee and files: the signature first, then the photos in the order taken.</summary>
    public static FieldVisitDto From(FieldVisit v) => new(
        v.Uuid, v.Employee?.Uuid ?? Guid.Empty,
        v.Employee != null ? $"{v.Employee.FirstName} {v.Employee.LastName}".Trim() : string.Empty,
        v.Employee?.EmployeeCode ?? string.Empty,
        v.ClientName, v.VisitPurpose, string.IsNullOrEmpty(v.CheckInAddress) ? null : v.CheckInAddress,
        v.CheckInTime, v.CheckInLatitude, v.CheckInLongitude, v.CheckOutTime, v.CheckOutLatitude, v.CheckOutLongitude,
        v.DistanceTraveledKm, v.MeetingNotes, v.IsOpen,
        v.Files.OrderBy(f => f.Kind).ThenBy(f => f.TakenAt).ThenBy(f => f.Id).Select(FieldVisitFileDto.From).ToList());
}
