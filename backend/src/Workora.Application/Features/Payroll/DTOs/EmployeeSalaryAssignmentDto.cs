namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// DTO representing an employee's assigned compensation structure.
/// </summary>
public record EmployeeSalaryAssignmentDto(
    int Id,
    Guid EmployeeId,
    int SalaryStructureId,
    string SalaryStructureName,
    decimal BaseSalary,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    IReadOnlyList<SalaryComponentDto> Components);
