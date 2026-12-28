using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Roles.Commands;

/// <summary>
/// Command to update the list of permissions assigned to a role.
/// </summary>
/// <param name="RoleId">The target role ID.</param>
/// <param name="PermissionIds">The complete list of permission IDs to assign.</param>
public record SetRolePermissionsCommand(
    Guid RoleId,
    List<Guid> PermissionIds
) : IRequest<ApiResponse<bool>>;
