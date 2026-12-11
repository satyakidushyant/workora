using MediatR;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Commands;

/// <summary>Creates a rotating roster for the active company.</summary>
/// <param name="Name">The roster name, unique in the company.</param>
/// <param name="Description">Optional notes.</param>
/// <param name="Days">The shift uuid of each cycle day in order; null for a day off.</param>
public record CreateShiftRosterCommand(string Name, string? Description, List<Guid?> Days) : IRequest<ApiResponse<ShiftRosterDto>>;
