namespace Workora.Application.Features.Companies.DTOs;

/// <summary>
/// Data transfer object representing a company summary.
/// </summary>
public record CompanyDto(
    int Id,
    Guid Uuid,
    string Name,
    string Code,
    string? RegistrationNumber,
    string? TaxId,
    string? Email,
    string? Phone,
    string? Website,
    bool HasLogo,
    int FiscalYearStartMonth,
    string Currency,
    string? Address,
    string? Tan,
    string? Gstin,
    string? PfEstablishmentCode,
    string? EsicEmployerCode,
    string? PtRegistrationNumber,
    string? StateCode,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    /// <summary>Row version to send back when saving, so a save over someone else's change is refused.</summary>
    public uint Version { get; init; }
}
