using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Commands;

/// <summary>
/// Command to delete a shift.
/// </summary>
public record DeleteShiftCommand(Guid Id) : IRequest<ApiResponse<bool>>;
