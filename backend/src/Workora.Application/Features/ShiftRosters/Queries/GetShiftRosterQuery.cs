using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Queries;

/// <summary>One roster of the active company.</summary>
/// <param name="Uuid">The roster.</param>
public record GetShiftRosterQuery(Guid Uuid) : IRequest<ApiResponse<ShiftRosterDto>>;
