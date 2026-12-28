using MediatR;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Companies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Commands;

/// <summary>
/// Command to update the primary company profile.
/// </summary>
public record UpdateCompanyProfileCommand(
    Guid? CompanyId,
    string Name,
    string? RegistrationNumber,
    string? TaxId,
    string? Email,
    string? Phone,
    string? Website,
    int FiscalYearStartMonth,
    string Currency,
    string? Address,
    string? Tan = null,
    string? Gstin = null,
    string? PfEstablishmentCode = null,
    string? EsicEmployerCode = null,
    string? PtRegistrationNumber = null,
    string? StateCode = null,
    uint? Version = null,
    string? TaxSignatoryName = null,
    string? TaxSignatoryDesignation = null) : IRequest<ApiResponse<CompanyDto>>
{
    /// <summary>The command with every statutory id in upper case and without spaces.</summary>
    public UpdateCompanyProfileCommand Normalized() => this with
    {
        RegistrationNumber = CompanyStatutoryIds.Normalize(RegistrationNumber),
        TaxId = CompanyStatutoryIds.Normalize(TaxId),
        Tan = CompanyStatutoryIds.Normalize(Tan),
        Gstin = CompanyStatutoryIds.Normalize(Gstin),
        PfEstablishmentCode = CompanyStatutoryIds.NormalizeCode(PfEstablishmentCode),
        EsicEmployerCode = CompanyStatutoryIds.Normalize(EsicEmployerCode),
        PtRegistrationNumber = CompanyStatutoryIds.NormalizeCode(PtRegistrationNumber),
        StateCode = CompanyStatutoryIds.Normalize(StateCode),
    };

    /// <summary>True when the company pays in rupees: CIN and PAN formats are then checked too.</summary>
    public bool IsIndian => string.Equals(Currency?.Trim(), "INR", StringComparison.OrdinalIgnoreCase);
}
