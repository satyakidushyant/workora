using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MediatR;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Application.Features.Authentication.Queries;
using Workora.Application.Features.Support.Commands;
using Workora.Application.Features.Support.DTOs;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for handling authentication-related endpoints.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Authentication
    /// <summary>
    /// Authenticates a user and returns a JWT and refresh token.
    /// </summary>
    /// <param name="command">The login credentials.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the authentication result.</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(ApiPolicyNames.LoginRateLimit)]
    public async Task<ApiResponse<AuthResultDto>> Login([FromBody] LoginCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Refreshes the access token using a valid refresh token.
    /// </summary>
    /// <param name="command">The refresh token command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with new tokens.</returns>
    [HttpPost("refresh-token")]
    [AllowAnonymous]
    public async Task<ApiResponse<AuthResultDto>> RefreshToken([FromBody] RefreshTokenCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Starts a support session in the organization portal from a one-time code made in the admin app (FR-AC.5).
    /// The code works once and for 60 seconds.
    /// </summary>
    /// <param name="command">The code.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The session's tokens and the organization opened.</returns>
    [HttpPost("support-session")]
    [AllowAnonymous]
    [EnableRateLimiting(ApiPolicyNames.LoginRateLimit)]
    public async Task<ApiResponse<SupportSessionDto>> StartSupportSession([FromBody] ExchangeSupportHandoffCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Re-issues the tokens with another company the user may use as the active company.
    /// </summary>
    /// <param name="command">The current refresh token and the company to switch to.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with new tokens.</returns>
    [HttpPost("switch-company")]
    [Authorize]
    public async Task<ApiResponse<AuthResultDto>> SwitchCompany([FromBody] SwitchCompanyCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Logs out a user by revoking their refresh tokens.
    /// </summary>
    /// <param name="command">The logout command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response indicating success.</returns>
    [HttpPost("logout")]
    [Authorize(Policy = PolicyNames.Auth.Logout)]
    public async Task<ApiResponse<LogoutResponseDto>> Logout([FromBody] LogoutCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Initiates the forgot password flow by sending a reset email.
    /// </summary>
    /// <param name="command">The forgot password command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response indicating success.</returns>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<ApiResponse<ForgotPasswordResponseDto>> ForgotPassword([FromBody] ForgotPasswordCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Resets a user's password using a valid reset token.
    /// </summary>
    /// <param name="command">The reset password command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response indicating success.</returns>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<ApiResponse<ResetPasswordResponseDto>> ResetPassword([FromBody] ResetPasswordCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Allows an authenticated user to change their password.
    /// </summary>
    /// <param name="command">The change password command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response indicating success.</returns>
    [HttpPost("change-password")]
    [Authorize(Policy = PolicyNames.Auth.ChangePassword)]
    public async Task<ApiResponse<ChangePasswordResponseDto>> ChangePassword([FromBody] ChangePasswordCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets the current authenticated user's profile details.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the user profile.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Auth.Me)]
    public async Task<ApiResponse<UserProfileDto>> GetMyProfile(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyProfileQuery(), cancellationToken);

    /// <summary>
    /// Revokes all sessions/refresh tokens for the current authenticated user.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response indicating success.</returns>
    [HttpPost("logout-all")]
    [Authorize(Policy = PolicyNames.Auth.LogoutAll)]
    public async Task<ApiResponse<LogoutResponseDto>> LogoutAll(CancellationToken cancellationToken = default)
        => await _mediator.Send(new LogoutAllCommand(), cancellationToken);

    #endregion

    #region Sessions
    /// <summary>
    /// Lists the signed-in user's active sessions (one per sign-in and device), newest activity first,
    /// with a readable device name and which one is this device (FR-03.6).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the active sessions.</returns>
    [HttpGet("sessions")]
    [Authorize(Policy = PolicyNames.Auth.Sessions)]
    public async Task<ApiResponse<IReadOnlyList<UserSessionDto>>> ListMySessions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new ListMySessionsQuery(), cancellationToken);

    /// <summary>
    /// Signs out one of the signed-in user's own sessions; its refresh and access tokens stop working at once.
    /// Choosing the current session signs this device out. Someone else's session is answered with 404.
    /// </summary>
    /// <param name="uuid">The session uuid from the sessions list.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response saying whether this device was signed out.</returns>
    [HttpDelete("sessions/{uuid:guid}")]
    [Authorize(Policy = PolicyNames.Auth.Sessions)]
    public async Task<ApiResponse<SignedOutSessionsDto>> RevokeMySession(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RevokeMySessionCommand(uuid), cancellationToken);

    /// <summary>
    /// Signs out every session of the signed-in user except this one ("sign out other devices").
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with how many sessions were signed out.</returns>
    [HttpPost("sessions/revoke-others")]
    [Authorize(Policy = PolicyNames.Auth.Sessions)]
    public async Task<ApiResponse<SignedOutSessionsDto>> RevokeOtherSessions(CancellationToken cancellationToken = default)
        => await _mediator.Send(new RevokeOtherSessionsCommand(), cancellationToken);

    #endregion
}
