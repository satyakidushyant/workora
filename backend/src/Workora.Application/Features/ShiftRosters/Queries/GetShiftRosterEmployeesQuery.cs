using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Queries;

/// <summary>The employees on a roster today or later, by name.</summary>
/// <param name="Uuid">The roster.</param>
public record GetShiftRosterEmployeesQuery(Guid Uuid) : IRequest<ApiResponse<List<RosterEmployeeDto>>>;
