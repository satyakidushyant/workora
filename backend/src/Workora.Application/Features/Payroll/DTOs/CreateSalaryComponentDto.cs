using System.Text.Json.Serialization;
using Workora.Application.Common.Serialization;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// Component item for creating a salary structure.
/// </summary>
public record CreateSalaryComponentDto(
    string Name,
    string Code,
    ComponentType Type,
    CalculationType CalculationType,
    decimal DefaultValue,
    bool IsTaxable,
    [property: JsonConverter(typeof(PlainTextJsonConverter))] string? Formula = null,
    bool? IsPfWage = null,
    bool? IsEsiWage = null);
