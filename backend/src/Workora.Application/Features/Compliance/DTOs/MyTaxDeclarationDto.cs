namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// The signed-in employee's declaration for a financial year, and whether they can still change it.
/// </summary>
public record MyTaxDeclarationDto(
    int FinancialYearStart,
    bool CanEdit,
    TaxDeclarationDto? Declaration);
