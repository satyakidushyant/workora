using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// An employee's investment declaration for a financial year.
/// </summary>
public record TaxDeclarationDto(
    int Id,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    int FinancialYearStart,
    TaxRegime Regime,
    decimal Section80C,
    decimal Section80D,
    decimal RentPaidAnnual,
    decimal HomeLoanInterest,
    decimal OtherDeductions,
    decimal TotalDeclared,
    TaxDeclarationStatus Status,
    string? ReviewerComments,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? ReviewedAt);

/// <summary>
/// The signed-in employee's declaration for a financial year, and whether they can still change it.
/// </summary>
public record MyTaxDeclarationDto(
    int FinancialYearStart,
    bool CanEdit,
    TaxDeclarationDto? Declaration);

/// <summary>
/// Gross pay and tax deducted for one month of a financial year.
/// </summary>
public record TdsMonthDto(int Month, int Year, bool HasPayslip, decimal Gross, decimal Tds);

/// <summary>
/// Yearly statement of salary and tax deducted at source for one employee.
/// </summary>
public record TdsStatementDto(
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string? Pan,
    string CompanyName,
    int FinancialYearStart,
    IReadOnlyList<TdsMonthDto> Months,
    decimal TotalGross,
    decimal TotalTds,
    TaxDeclarationDto? Declaration);
