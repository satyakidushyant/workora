namespace Workora.Application.Features.Reports.DTOs;

/// <summary>One leave type: days allocated to people in place, approved days taken, days waiting for approval.</summary>
/// <param name="Rate">Taken over allocated, in per cent; null when nothing was allocated.</param>
public sealed record LeaveTypeUsageDto(string LeaveType, decimal Allocated, decimal Taken, decimal Pending, int Employees, decimal? Rate);
