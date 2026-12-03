namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// Request payload for clocking out.
/// </summary>
public record CheckOutRequestDto(
    string? Remarks);
