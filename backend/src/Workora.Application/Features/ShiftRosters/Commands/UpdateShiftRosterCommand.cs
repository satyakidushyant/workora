using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Commands;

/// <summary>Changes a roster. Its days cannot change while anyone is on it.</summary>
/// <param name="Uuid">The roster.</param>
/// <param name="Name">The roster name, unique in the company.</param>
/// <param name="Description">Optional notes.</param>
/// <param name="Days">The shift uuid of each cycle day in order; null for a day off.</param>
public record UpdateShiftRosterCommand(Guid Uuid, string Name, string? Description, List<Guid?> Days) : IRequest<ApiResponse<ShiftRosterDto>>;
