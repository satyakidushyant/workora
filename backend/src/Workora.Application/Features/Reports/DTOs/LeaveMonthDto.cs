namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Approved leave days starting in a month.</summary>
public sealed record LeaveMonthDto(int Month, decimal Taken);
