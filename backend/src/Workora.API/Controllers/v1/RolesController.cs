using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Roles.Commands;
using Workora.Application.Features.Roles.DTOs;
using Workora.Application.Features.Roles.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing system and custom roles.
/// </summary>
[ApiController]
[Route("api/v1/roles")]
[RequiresModule(ModuleCodes.Roles)]
public class RolesController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="RolesController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public RolesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Roles
    /// <summary>
    /// Lists all roles with pagination and search filtering.
    /// </summary>
    /// <param name="query">The query parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of roles.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Roles.View)]
    public async Task<ApiResponse<PagedResponse<RoleDto>>> GetRoles([FromQuery] GetRolesListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets role details including assigned permissions by ID.
    /// </summary>
    /// <param name="id">The role ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The role detail object.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Roles.View)]
    public async Task<ApiResponse<RoleDetailDto>> GetRoleById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetRoleByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new custom or system role.
    /// </summary>
    /// <param name="command">The role creation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created role summary.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Roles.Create)]
    public async Task<ApiResponse<RoleDto>> CreateRole([FromBody] CreateRoleCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing role's name and description.
    /// </summary>
    /// <param name="id">The role ID.</param>
    /// <param name="command">The update command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated role summary.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Roles.Update)]
    public async Task<ApiResponse<RoleDto>> UpdateRole(Guid id, [FromBody] UpdateRoleCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Deletes a custom role (protected system roles and in-use roles cannot be deleted).
    /// </summary>
    /// <param name="id">The role ID to delete.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Roles.Delete)]
    public async Task<ApiResponse<bool>> DeleteRole(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteRoleCommand(id), cancellationToken);

    /// <summary>
    /// Sets the full list of permissions assigned to a role.
    /// </summary>
    /// <param name="id">The target role ID.</param>
    /// <param name="command">The permission IDs command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = PolicyNames.Roles.ManagePermissions)]
    public async Task<ApiResponse<bool>> SetRolePermissions(Guid id, [FromBody] SetRolePermissionsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { RoleId = id }, cancellationToken);

    /// <summary>
    /// Clones an existing role along with its assigned permissions as a new role.
    /// </summary>
    /// <param name="id">The source role ID.</param>
    /// <param name="command">The clone command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new cloned role summary.</returns>
    [HttpPost("{id:guid}/clone")]
    [Authorize(Policy = PolicyNames.Roles.Create)]
    public async Task<ApiResponse<RoleDto>> CloneRole(Guid id, [FromBody] CloneRoleCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { SourceRoleId = id }, cancellationToken);

    #endregion
}
