using MediatR;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Application.Features.Authentication.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Handlers;

/// <summary>
/// The signed-in user's own sessions and devices (FR-03.6): list them, sign one out, or sign out all others.
/// Works the same for organization users and Workora staff. Only the caller's own sessions are ever read or changed;
/// a session of someone else is answered as not found.
/// </summary>
public sealed class MySessionHandlers :
    IRequestHandler<ListMySessionsQuery, ApiResponse<IReadOnlyList<UserSessionDto>>>,
    IRequestHandler<RevokeMySessionCommand, ApiResponse<SignedOutSessionsDto>>,
    IRequestHandler<RevokeOtherSessionsCommand, ApiResponse<SignedOutSessionsDto>>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContextSetter _tenantContext;
    private readonly IClientInfo _client;
    private readonly ILogger<MySessionHandlers> _logger;

    /// <summary>Initializes a new instance of the <see cref="MySessionHandlers"/> class.</summary>
    /// <param name="currentUser">The signed-in user.</param>
    /// <param name="users">The user repository.</param>
    /// <param name="refreshTokens">The refresh token repository.</param>
    /// <param name="unitOfWork">The unit of work.</param>
    /// <param name="tenantContext">The tenant scope of the request.</param>
    /// <param name="client">The caller's address and browser, for the log.</param>
    /// <param name="logger">The logger.</param>
    public MySessionHandlers(
        ICurrentUserService currentUser,
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IUnitOfWork unitOfWork,
        ITenantContextSetter tenantContext,
        IClientInfo client,
        ILogger<MySessionHandlers> logger)
    {
        _currentUser = currentUser;
        _users = users;
        _refreshTokens = refreshTokens;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
        _client = client;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<UserSessionDto>>> Handle(ListMySessionsQuery request, CancellationToken cancellationToken)
    {
        var user = await CallerAsync(cancellationToken);
        var tokens = await _refreshTokens.GetActiveSessionsByUserIdAsync(user.Id, cancellationToken);
        var current = _currentUser.SessionId;

        IReadOnlyList<UserSessionDto> sessions = tokens
            .GroupBy(t => t.SessionUuid)
            .Select(g => g.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id).First())
            .Select(t => UserSessionDto.From(t, current))
            .OrderByDescending(s => s.LastActiveAt)
            .Take(SessionLimits.MaxListed)
            .ToList();

        return ApiResponse<IReadOnlyList<UserSessionDto>>.Success(sessions);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SignedOutSessionsDto>> Handle(RevokeMySessionCommand request, CancellationToken cancellationToken)
    {
        var user = await CallerAsync(cancellationToken);

        // Read by the caller's id and the session together: another user's session is simply not found.
        var tokens = await _refreshTokens.GetActiveBySessionAsync(user.Id, request.SessionId, cancellationToken);
        if (tokens.Count == 0)
        {
            throw new NotFoundException(AuthMessages.SessionNotFound);
        }

        foreach (var token in tokens)
        {
            token.Revoke();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var isCurrent = request.SessionId == _currentUser.SessionId;
        _logger.LogInformation(AuthLogMessages.SessionSignedOut, user.Uuid, request.SessionId, tokens.Count, isCurrent, _client.IpAddress);

        return ApiResponse<SignedOutSessionsDto>.Success(new SignedOutSessionsDto(1, isCurrent), AuthMessages.SessionSignedOut);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SignedOutSessionsDto>> Handle(RevokeOtherSessionsCommand request, CancellationToken cancellationToken)
    {
        var user = await CallerAsync(cancellationToken);
        var current = _currentUser.SessionId;

        // An access token issued before sessions had a sid cannot tell which session is its own: every session ends,
        // this one included, and the answer says so.
        var others = (await _refreshTokens.GetActiveTrackedByUserIdAsync(user.Id, cancellationToken))
            .Where(t => current == null || t.SessionUuid != current.Value)
            .ToList();

        foreach (var token in others)
        {
            token.Revoke();
        }

        var sessions = others.Select(t => t.SessionUuid).Distinct().Count();
        if (others.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(AuthLogMessages.OtherSessionsSignedOut, user.Uuid, sessions, others.Count, current, _client.IpAddress);

        return ApiResponse<SignedOutSessionsDto>.Success(
            new SignedOutSessionsDto(sessions, current == null && sessions > 0), AuthMessages.OtherSessionsSignedOut);
    }

    /// <summary>
    /// Loads the signed-in user. Runs in the system scope: the queries below are always limited to this user's id
    /// (from the signed token), and a Workora staff member in support mode has an organization scope that would hide
    /// their own platform-level account and tokens.
    /// </summary>
    private async Task<User> CallerAsync(CancellationToken cancellationToken)
    {
        var userUuid = _currentUser.UserId ?? throw new UnauthorizedException(AuthMessages.UserIsNotAuthenticated);
        _tenantContext.SetSystem();
        return await _users.GetByUuidAsync(userUuid, cancellationToken)
               ?? throw new UnauthorizedException(UserMessages.NotFound);
    }
}
