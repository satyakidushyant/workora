using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.Application.Features.PlatformUsers.Commands;
using Workora.Application.Features.PlatformUsers.DTOs;
using Workora.Application.Features.PlatformUsers.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Workora staff accounts (FR-04.9): SuperAdmin, PlatformSupport and PlatformBilling users, without an organization. Only SuperAdmins
/// (<c>superadmin.users</c>) may list, invite, change or deactivate them. Accounts are addressed by Uuid (FR-04.10).
/// </summary>
[ApiController]
[Route("api/v1/superadmin/users")]
[Authorize(Policy = PolicyNames.Superadmin.Users)]
public class PlatformUsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public PlatformUsersController(IMediator mediator) => _mediator = mediator;

    #region Staff accounts

    /// <summary>
    /// Lists Workora staff accounts by name, with their role, state and whether an invitation is still open.
    /// </summary>
    /// <param name="search">Part of a name or email.</param>
    /// <param name="isActive">Only active (true) or deactivated (false) accounts.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The accounts.</returns>
    [HttpGet]
    public async Task<ApiResponse<IReadOnlyList<PlatformUserDto>>> List([FromQuery] string? search = null, [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPlatformUsersQuery(search, isActive), cancellationToken);

    /// <summary>
    /// Creates a staff account with one platform role and emails an invitation to set the password (the link works for 7 days).
    /// </summary>
    /// <param name="command">Email, name and role.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new account.</returns>
    [HttpPost]
    public async Task<ApiResponse<PlatformUserDto>> Invite([FromBody] InvitePlatformUserCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes the role of another staff account; they are signed out everywhere. The last active SuperAdmin keeps the role.
    /// </summary>
    /// <param name="uuid">The account.</param>
    /// <param name="request">The new role.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account.</returns>
    [HttpPut("{uuid:guid}/role")]
    public async Task<ApiResponse<PlatformUserDto>> ChangeRole(Guid uuid, [FromBody] ChangePlatformRoleRequest request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ChangePlatformUserRoleCommand(uuid, request.Role), cancellationToken);

    /// <summary>
    /// Deactivates another staff account: they are signed out everywhere and cannot sign in. The last active SuperAdmin stays.
    /// </summary>
    /// <param name="uuid">The account.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account.</returns>
    [HttpPatch("{uuid:guid}/deactivate")]
    public async Task<ApiResponse<PlatformUserDto>> Deactivate(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetPlatformUserActiveCommand(uuid, false), cancellationToken);

    /// <summary>
    /// Reactivates a staff account.
    /// </summary>
    /// <param name="uuid">The account.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account.</returns>
    [HttpPatch("{uuid:guid}/activate")]
    public async Task<ApiResponse<PlatformUserDto>> Activate(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetPlatformUserActiveCommand(uuid, true), cancellationToken);

    /// <summary>
    /// Emails a new invitation link to set the password.
    /// </summary>
    /// <param name="uuid">The account.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account.</returns>
    [HttpPost("{uuid:guid}/invitation")]
    public async Task<ApiResponse<PlatformUserDto>> ResendInvitation(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ResendPlatformInvitationCommand(uuid), cancellationToken);

    #endregion
}

/// <summary>A new platform role: SuperAdmin, PlatformSupport or PlatformBilling.</summary>
public sealed record ChangePlatformRoleRequest(string Role);
