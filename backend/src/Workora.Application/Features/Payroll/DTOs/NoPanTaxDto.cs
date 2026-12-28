namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>An employee taxed at the 20% rate in a run because no PAN was on file when it was calculated (FR-29.4).</summary>
/// <param name="EmployeeId">The employee's uuid.</param>
/// <param name="EmployeeCode">The employee code.</param>
/// <param name="EmployeeName">The employee's name.</param>
/// <param name="Tax">The tax the run deducts.</param>
/// <param name="PanAdded">Whether a PAN has been added since; calculating again then uses the normal tax.</param>
public sealed record NoPanTaxDto(Guid EmployeeId, string EmployeeCode, string EmployeeName, decimal Tax, bool PanAdded);
