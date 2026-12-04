namespace Workora.Application.Features.Reports.DTOs;

/// <summary>One approved payroll month.</summary>
/// <param name="Change">Gross against the month before it, in per cent; null for the first.</param>
public sealed record PayrollPeriodDto(int Year, int Month, int Employees, decimal Gross, decimal Deductions, decimal Net, decimal AverageGross, decimal? Change);
