namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// DTO representing an employee's assigned compensation structure.
/// </summary>
public record EmployeeSalaryAssignmentDto(
    Guid Id,
    Guid EmployeeId,
    Guid SalaryStructureId,
    string SalaryStructureName,
    decimal BaseSalary,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    IReadOnlyList<SalaryComponentDto> Components);
