namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// The company's gratuity provision on a date.
/// </summary>
/// <param name="AsOf">The date of the provision.</param>
/// <param name="Rows">Each employee in service on the date, by code.</param>
/// <param name="TotalProvision">The gratuity of everyone in the report.</param>
/// <param name="PayableCount">How many have completed the qualifying years.</param>
/// <param name="WithoutSalary">How many have no salary on the date (shown with no amount).</param>
public record GratuityReportDto(
    DateOnly AsOf,
    IReadOnlyList<GratuityRowDto> Rows,
    decimal TotalProvision,
    int PayableCount,
    int WithoutSalary);

/// <summary>
/// One employee's gratuity.
/// </summary>
/// <param name="EmployeeId">The employee.</param>
/// <param name="EmployeeCode">The employee's code.</param>
/// <param name="EmployeeName">The employee's name.</param>
/// <param name="DepartmentName">The employee's department.</param>
/// <param name="HireDate">The date service started.</param>
/// <param name="ServiceYears">Completed years of service.</param>
/// <param name="ServiceMonths">Completed months beyond the years.</param>
/// <param name="CountedYears">The years the amount counts (a part year over six months counts).</param>
/// <param name="MonthlyBasic">The monthly basic on the date, or null without a salary.</param>
/// <param name="Amount">The gratuity.</param>
/// <param name="Payable">True once five years are completed.</param>
public record GratuityRowDto(
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string? DepartmentName,
    DateOnly HireDate,
    int ServiceYears,
    int ServiceMonths,
    int CountedYears,
    decimal? MonthlyBasic,
    decimal Amount,
    bool Payable);
