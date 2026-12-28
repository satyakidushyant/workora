using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Commands;

/// <summary>
/// Command to bulk assign rotational shift roster for a group of employees.
/// </summary>
public record AssignRotationalRosterCommand(
    List<Guid> EmployeeIds,
    Guid ShiftId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo = null) : IRequest<ApiResponse<bool>>;
