namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Payroll of one department or company; <paramref name="Share"/> is its part of gross, in per cent.</summary>
public sealed record PayrollGroupDto(string Label, int Employees, decimal Gross, decimal Net, decimal Share);
