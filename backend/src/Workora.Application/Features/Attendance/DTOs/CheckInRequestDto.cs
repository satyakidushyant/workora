namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// Request payload for clocking in.
/// </summary>
public record CheckInRequestDto(
    string? Remarks);
