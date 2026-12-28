using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Roles.Commands;

/// <summary>
/// Command to delete a role.
/// </summary>
/// <param name="Id">The role ID to delete.</param>
public record DeleteRoleCommand(Guid Id) : IRequest<ApiResponse<bool>>;
