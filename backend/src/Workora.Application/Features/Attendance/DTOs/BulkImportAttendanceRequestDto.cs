namespace Workora.Application.Features.Attendance.DTOs;

/// <summary>
/// Request payload for bulk importing attendance.
/// </summary>
public record BulkImportAttendanceRequestDto(
    IReadOnlyList<BulkImportAttendanceItemDto> Records);
