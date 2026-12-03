using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Maps tax declarations to DTOs.
/// </summary>
public static class TaxDeclarationMapper
{
    /// <summary>Maps a declaration (with its employee loaded) to a DTO.</summary>
    public static TaxDeclarationDto ToDto(TaxDeclaration d) => new(
        d.Id,
        d.EmployeeId,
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
        d.ReviewedAt);
}
