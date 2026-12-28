using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// DTO representing a line item on a payslip.
/// </summary>
public record PayslipItemDto(
    Guid Id,
    string ComponentName,
    string ComponentCode,
    ComponentType Type,
    decimal Amount);
