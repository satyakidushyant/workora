using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Commands;

/// <summary>
/// Command to swap assigned shift rosters between two employees.
/// </summary>
public record SwapEmployeeShiftsCommand(
    Guid EmployeeId1,
    Guid EmployeeId2,
    DateOnly SwapDate) : IRequest<ApiResponse<bool>>;
