using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// DTO representing a salary component line item.
/// </summary>
public record SalaryComponentDto(
    Guid Id,
    Guid SalaryStructureId,
    string Name,
    string Code,
    ComponentType Type,
    CalculationType CalculationType,
    decimal DefaultValue,
    bool IsTaxable,
    string? Formula,
    bool IsPfWage,
    bool IsEsiWage);
