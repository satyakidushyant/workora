using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Commands;

/// <summary>
/// Command to assign a shift to an employee.
/// </summary>
public record AssignShiftCommand(
    Guid EmployeeId,
    Guid ShiftId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo) : IRequest<ApiResponse<bool>>;
