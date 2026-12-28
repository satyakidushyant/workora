namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// The statutory bonus for a financial year.
/// </summary>
/// <param name="FinancialYearStart">The year the financial year starts in.</param>
/// <param name="Rate">The bonus rate, in percent.</param>
/// <param name="Rows">Each eligible employee, by code.</param>
/// <param name="TotalBonusWages">The year's bonus wages of everyone in the report.</param>
/// <param name="TotalBonus">The bonus of everyone in the report.</param>
/// <param name="NotEligible">How many were paid in the year with no month counting (basic above 21,000).</param>
/// <param name="PayrollMonths">How many months of the year have an approved payroll.</param>
public record BonusReportDto(
    int FinancialYearStart,
    decimal Rate,
    IReadOnlyList<BonusRowDto> Rows,
    decimal TotalBonusWages,
    decimal TotalBonus,
    int NotEligible,
    int PayrollMonths);

/// <summary>
/// One employee's bonus.
/// </summary>
/// <param name="EmployeeId">The employee.</param>
/// <param name="EmployeeCode">The employee's code.</param>
/// <param name="EmployeeName">The employee's name.</param>
/// <param name="Months">The months that count.</param>
/// <param name="BonusWages">The year's bonus wages.</param>
/// <param name="Bonus">The bonus.</param>
public record BonusRowDto(
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    int Months,
    decimal BonusWages,
    decimal Bonus);
