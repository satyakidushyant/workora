namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// Request payload for creating a salary structure.
/// </summary>
public record CreateSalaryStructureRequestDto(
    Guid CompanyId,
    string Name,
    string? Description,
    IReadOnlyList<CreateSalaryComponentDto> Components);
