namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// DTO representing a salary structure template.
/// </summary>
public record SalaryStructureDto(
    int Id,
    Guid Uuid,
    Guid CompanyId,
    string Name,
    string? Description,
    IReadOnlyList<SalaryComponentDto> Components,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    /// <summary>Row version to send back when saving, so a save over someone else's change is refused.</summary>
    public uint Version { get; init; }
}
