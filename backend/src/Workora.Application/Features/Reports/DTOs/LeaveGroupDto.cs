namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Leave of one department or company.</summary>
public sealed record LeaveGroupDto(string Label, decimal Taken, decimal Pending, int Employees);
