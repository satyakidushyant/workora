namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// Request payload for assigning a salary structure to an employee.
/// </summary>
public record AssignSalaryStructureRequestDto(
    Guid EmployeeId,
    Guid SalaryStructureId,
    decimal BaseSalary,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);
