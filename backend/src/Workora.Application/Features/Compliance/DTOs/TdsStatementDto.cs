using Workora.Application.Common.Security;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// Yearly statement of salary and tax deducted at source for one employee.
/// </summary>
public record TdsStatementDto(
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    [property: SensitiveData] string? Pan,
    string CompanyName,
    int FinancialYearStart,
    IReadOnlyList<TdsMonthDto> Months,
    decimal TotalGross,
    decimal TotalTds,
    TaxDeclarationDto? Declaration);
