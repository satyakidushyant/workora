namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Attendance days of a group in the month.</summary>
/// <param name="Rate">Days attended (a half day counts half) over days to be worked, in per cent; null when there were none.</param>
/// <param name="LateRate">Late days over days attended, in per cent; null when there were none.</param>
public sealed record AttendanceGroupDto(string Label, int Present, int Late, int HalfDay, int Absent, int OnLeave, decimal? Rate, decimal? LateRate);
