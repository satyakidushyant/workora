using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Commands;

/// <summary>Deletes a roster nobody is on.</summary>
/// <param name="Uuid">The roster.</param>
public record DeleteShiftRosterCommand(Guid Uuid) : IRequest<ApiResponse<bool>>;
