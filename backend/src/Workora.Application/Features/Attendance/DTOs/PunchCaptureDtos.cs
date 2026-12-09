using Workora.Application.Common.Models;

namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// What the company asks for with a check-in: the browser's location (refused beyond the branch radius when the branch has one) and a
/// selfie; with the branch's name and radius to tell the employee.
/// </summary>
public sealed record CheckInOptionsDto(bool Location, bool Selfie, string? BranchName, bool BranchHasLocation, int? RadiusMeters);

/// <summary>A selfie's file.</summary>
public sealed record AttendanceSelfieContent(Stream Content, string FileName, string ContentType) : IFileContent;
