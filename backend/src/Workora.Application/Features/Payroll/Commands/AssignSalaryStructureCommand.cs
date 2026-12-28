using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Commands;

/// <summary>
/// Command to assign a salary compensation structure and base pay rate to an employee.
/// </summary>
public record AssignSalaryStructureCommand(
    Guid EmployeeId,
    Guid SalaryStructureId,
    decimal BaseSalary,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo) : IRequest<ApiResponse<bool>>;
