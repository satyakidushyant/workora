using Workora.Application.Common.Models;

namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// What the company asks for with a check-in: the browser's location (refused beyond the branch radius when the branch has one) and a
/// selfie; with the branch's name, place and radius so the check-in screen can show how far the employee is from the office.
/// </summary>
public sealed record CheckInOptionsDto(bool Location, bool Selfie, string? BranchName, bool BranchHasLocation, int? RadiusMeters,
    decimal? BranchLatitude = null, decimal? BranchLongitude = null);

/// <summary>The street address near a position, or null when none was found.</summary>
public sealed record PlaceDto(string? Address);

/// <summary>A selfie's file.</summary>
public sealed record AttendanceSelfieContent(Stream Content, string FileName, string ContentType) : IFileContent;
