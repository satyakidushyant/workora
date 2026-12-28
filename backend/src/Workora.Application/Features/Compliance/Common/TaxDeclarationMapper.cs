using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Maps tax declarations to DTOs.
/// </summary>
public static class TaxDeclarationMapper
{
    /// <summary>Maps a declaration (with its employee loaded) to a DTO.</summary>
    public static TaxDeclarationDto ToDto(TaxDeclaration d) => new(
        d.Uuid,
        d.Employee?.Uuid ?? Guid.Empty,
        d.Employee?.EmployeeCode ?? string.Empty,
        d.Employee != null ? $"{d.Employee.FirstName} {d.Employee.LastName}".Trim() : string.Empty,
        d.FinancialYearStart,
        d.Regime,
        d.Section80C,
        d.Section80D,
        d.RentPaidAnnual,
        d.HomeLoanInterest,
        d.OtherDeductions,
        d.Section80C + d.Section80D + d.RentPaidAnnual + d.HomeLoanInterest + d.OtherDeductions,
        d.Status,
        d.ReviewerComments,
        d.SubmittedAt,
        d.ReviewedAt,
        d.Proofs.OrderBy(p => p.Section).ThenBy(p => p.UploadedAt).Select(ToDto).ToList(),
        TaxProofRules.Summary(d).Select(s => new TaxProofSectionDto(s.Section, s.Declared, s.Verified, s.Pending, s.Allowed)).ToList(),
        d.Proofs.Count(p => p.Status == TaxProofStatus.Pending),
        d.ProofsClosedAt,
        d.RentCity,
        d.PreviousEmployerIncome,
        d.PreviousEmployerTax);

    /// <summary>Maps a proof to a DTO.</summary>
    public static TaxProofDto ToDto(TaxDeclarationProof p) =>
        new(p.Uuid, p.Section, p.Amount, p.Description, p.FileName, p.ContentType, p.SizeBytes, p.UploadedAt, p.Status, p.ReviewerComments, p.ReviewedAt);
}
