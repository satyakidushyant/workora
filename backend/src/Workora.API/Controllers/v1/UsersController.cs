using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Users.Commands;
using Workora.Application.Features.Users.DTOs;
using Workora.Application.Features.Users.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing system user accounts.
/// </summary>
[ApiController]
[Route("api/v1/users")]
[RequiresModule(ModuleCodes.Users)]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Users
    /// <summary>
    /// Lists system users with pagination and optional filtering.
    /// </summary>
    /// <param name="query">The query parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of users.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Users.View)]
    public async Task<ApiResponse<PagedResponse<UserDto>>> GetUsers([FromQuery] GetUsersListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets the current authenticated user's own account profile.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The user's account details.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Auth.Me)]
    public async Task<ApiResponse<UserDetailDto>> GetMyAccount(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyAccountQuery(), cancellationToken);

    /// <summary>
    /// Gets detailed information for a single user by ID.
    /// </summary>
    /// <param name="id">The unique identifier of the user.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The user detail DTO.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Users.View)]
    public async Task<ApiResponse<UserDetailDto>> GetUserById(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetUserByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new user account.
    /// </summary>
    /// <param name="command">The user creation parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created user summary.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Users.Create)]
    public async Task<ApiResponse<UserDto>> CreateUser([FromBody] CreateUserCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates profile details for an existing user account.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="dto">The update request parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated user summary.</returns>
    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Users.Update)]
    public async Task<ApiResponse<UserDto>> UpdateUser(int id, [FromBody] UpdateUserRequestDto dto, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateUserCommand(id, dto.FirstName, dto.LastName, dto.EmployeeId), cancellationToken);

    /// <summary>
    /// Deactivates a user account.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Policy = PolicyNames.Users.Deactivate)]
    public async Task<ApiResponse<bool>> DeactivateUser(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeactivateUserCommand(id), cancellationToken);

    /// <summary>
    /// Reactivates a previously deactivated user account.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("{id:int}/activate")]
    [Authorize(Policy = PolicyNames.Users.Deactivate)]
    public async Task<ApiResponse<bool>> ActivateUser(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ActivateUserCommand(id), cancellationToken);

    /// <summary>
    /// Unlocks an account locked after wrong passwords and clears its count of failed attempts.
    /// </summary>
    /// <param name="id">The target user ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPatch("{id:int}/unlock")]
    [Authorize(Policy = PolicyNames.Users.Deactivate)]
    public async Task<ApiResponse<bool>> UnlockUser(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UnlockUserCommand(id), cancellationToken);

    /// <summary>
    /// Assigns roles to a user account.
    /// </summary>
    /// <param name="id">The target user ID.</param>
    /// <param name="dto">The role assignment parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("{id:int}/roles")]
    [Authorize(Policy = PolicyNames.Users.AssignRoles)]
    public async Task<ApiResponse<bool>> AssignRoles(int id, [FromBody] AssignRolesDto dto, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AssignUserRolesCommand(id, dto.RoleIds), cancellationToken);

    /// <summary>
    /// Gets the companies a user may work in.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the user's companies.</returns>
    [HttpGet("{id:int}/company-access")]
    [Authorize(Policy = PolicyNames.Users.View)]
    public async Task<ApiResponse<List<UserCompanyAccessDto>>> GetCompanyAccess(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetUserCompanyAccessQuery(id), cancellationToken);

    /// <summary>
    /// Sets the companies a user may work in and their default company.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="request">The companies the user may use.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the user's companies.</returns>
    [HttpPut("{id:int}/company-access")]
    [Authorize(Policy = PolicyNames.Users.AssignRoles)]
    public async Task<ApiResponse<List<UserCompanyAccessDto>>> SetCompanyAccess(int id, [FromBody] SetUserCompanyAccessRequest request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetUserCompanyAccessCommand(id, request.CompanyUuids, request.DefaultCompanyUuid), cancellationToken);

    /// <summary>
    /// Hard-deletes a user account.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = PolicyNames.Users.Delete)]
    public async Task<ApiResponse<bool>> DeleteUser(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteUserCommand(id), cancellationToken);

    /// <summary>
    /// Resets a user's password (triggered by an administrator).
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="dto">The password reset request parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("{id:int}/reset-password")]
    [Authorize(Policy = PolicyNames.Users.Manage)]
    public async Task<ApiResponse<bool>> AdminResetPassword(int id, [FromBody] AdminResetPasswordRequestDto dto, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AdminResetPasswordCommand(id, dto.NewPassword), cancellationToken);

    /// <summary>
    /// Emails the user a link to choose a new password, valid for 24 hours; nobody else learns the password.
    /// </summary>
    /// <param name="id">The user ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("{id:int}/send-password-link")]
    [Authorize(Policy = PolicyNames.Users.Manage)]
    public async Task<ApiResponse<bool>> SendPasswordLink(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SendPasswordLinkCommand(id), cancellationToken);

    #endregion
}
