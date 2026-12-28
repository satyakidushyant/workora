using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Commands;

/// <summary>Puts employees on a roster from a start date; all of them or none.</summary>
/// <param name="Uuid">The roster.</param>
/// <param name="EmployeeIds">The employees.</param>
/// <param name="StartDate">The first day on the roster.</param>
/// <param name="StartDay">The cycle day (from 1) worked on the start date.</param>
public record AssignShiftRosterCommand(Guid Uuid, List<Guid> EmployeeIds, DateOnly StartDate, int StartDay) : IRequest<ApiResponse<RosterAssignResultDto>>;
