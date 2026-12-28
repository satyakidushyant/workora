using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Commands;

/// <summary>Ends an employee's roster after a day; ending it the day before it starts cancels it.</summary>
/// <param name="Id">The employee's roster assignment.</param>
/// <param name="EndDate">The last day on the roster.</param>
public record EndEmployeeRosterCommand(Guid Id, DateOnly EndDate) : IRequest<ApiResponse<RosterEmployeeDto>>;
