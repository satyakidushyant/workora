using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>
/// An employee's investment declaration for a financial year, with its proofs (FR-29.5).
/// </summary>
public record TaxDeclarationDto(
    Guid Id,
    Guid EmployeeId,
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
    DateTimeOffset? ReviewedAt,
    IReadOnlyList<TaxProofDto> Proofs,
    IReadOnlyList<TaxProofSectionDto> Sections,
    int ProofsPending,
    DateTimeOffset? ProofsClosedAt,
    RentCity? RentCity,
    decimal PreviousEmployerIncome,
    decimal PreviousEmployerTax);
