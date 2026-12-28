using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Commands;

/// <summary>
/// Command to end / unassign an active shift from an employee.
/// </summary>
public record UnassignShiftCommand(Guid EmployeeId, DateOnly EffectiveTo) : IRequest<ApiResponse<bool>>;
