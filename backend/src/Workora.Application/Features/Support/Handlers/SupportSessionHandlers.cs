using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Support.Commands;
using Workora.Application.Features.Support.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Support.Handlers;

/// <summary>
/// Moves a Workora staff member from the admin app into the organization portal in support mode (FR-AC.5): the admin
/// app asks for a one-time code, the portal exchanges it for a session of its own. The organization and reason then
/// travel on every request as <c>X-Tenant-Id</c> and <c>X-Support-Reason</c>, where the tenant middleware audits them.
/// </summary>
public sealed class SupportSessionHandlers :
    IRequestHandler<CreateSupportHandoffCommand, ApiResponse<SupportHandoffDto>>,
    IRequestHandler<ExchangeSupportHandoffCommand, ApiResponse<SupportSessionDto>>
{
    private const int AccessTokenSeconds = 15 * 60;

    private readonly ISupportHandoffStore _handoffs;
    private readonly ITenantSnapshotProvider _tenants;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;
    private readonly IPermissionRepository _permissions;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly ITokenService _tokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly IClientInfo _client;
    private readonly ITenantContextSetter _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportSessionHandlers"/> class.
    /// </summary>
    public SupportSessionHandlers(
        ISupportHandoffStore handoffs,
        ITenantSnapshotProvider tenants,
        ICurrentUserService currentUser,
        IUserRepository users,
        IPermissionRepository permissions,
        IRefreshTokenRepository refreshTokens,
        ITokenService tokens,
        IUnitOfWork unitOfWork,
        IDateTimeProvider clock,
        IClientInfo client,
        ITenantContextSetter tenantContext)
    {
        _tenantContext = tenantContext;
        _handoffs = handoffs;
        _tenants = tenants;
        _currentUser = currentUser;
        _users = users;
        _permissions = permissions;
        _refreshTokens = refreshTokens;
        _tokens = tokens;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _client = client;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SupportHandoffDto>> Handle(CreateSupportHandoffCommand request, CancellationToken cancellationToken)
    {
        if (request.AllowChanges && !_currentUser.HasPermission(TenancyPermissions.SupportWrite))
        {
            throw new ForbiddenException(SupportMessages.ChangesNotAllowed);
        }

        _ = await _tenants.GetByUuidAsync(request.TenantUuid, cancellationToken)
            ?? throw new NotFoundException(PlatformMessages.OrganizationNotFound);
        var user = await _users.GetByUuidAsync(_currentUser.UserId ?? Guid.Empty, cancellationToken)
            ?? throw new UnauthorizedException(UserMessages.NotFound);

        var code = _tokens.GenerateRefreshToken();
        var now = _clock.UtcNow;
        var handoff = SupportHandoff.Create(user.Id, request.TenantUuid, _tokens.HashToken(code), request.Reason, request.AllowChanges, now, SupportLimits.HandoffLifetime);
        await _handoffs.AddAsync(handoff, cancellationToken);

        return ApiResponse<SupportHandoffDto>.Success(new SupportHandoffDto(code, handoff.ExpiresAt), SupportMessages.HandoffReady);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SupportSessionDto>> Handle(ExchangeSupportHandoffCommand request, CancellationToken cancellationToken)
    {
        // The call carries no token yet, so the staff account is read outside any tenant, as on a token refresh.
        _tenantContext.SetSystem();
        var handoff = await _handoffs.RedeemAsync(_tokens.HashToken(request.Code.Trim()), _clock.UtcNow, cancellationToken)
                      ?? throw new UnauthorizedException(SupportMessages.HandoffInvalid);

        var user = await _users.GetByIdAsync(handoff.UserId, cancellationToken);
        if (user is not { IsActive: true } || user.TenantId is not null)
        {
            throw new UnauthorizedException(SupportMessages.HandoffInvalid);
        }

        var roles = user.UserRoles.Where(ur => ur.Role != null).Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = roles.Contains(RoleNames.SuperAdmin)
            ? (await _permissions.GetAllAsync(cancellationToken)).Select(p => p.Code).Distinct().ToList()
            : user.UserRoles.Where(ur => ur.Role != null)
                .SelectMany(ur => ur.Role.RolePermissions)
                .Where(rp => rp.Permission != null)
                .Select(rp => rp.Permission.Code)
                .Distinct()
                .ToList();

        // The permissions are read again now: a role changed since the code was made counts.
        if (!permissions.Contains(TenancyPermissions.Support, StringComparer.OrdinalIgnoreCase) ||
            (handoff.AllowChanges && !permissions.Contains(TenancyPermissions.SupportWrite, StringComparer.OrdinalIgnoreCase)))
        {
            throw new ForbiddenException(SupportMessages.ChangesNotAllowed);
        }

        var tenant = await _tenants.GetByUuidAsync(handoff.TenantUuid, cancellationToken)
                     ?? throw new NotFoundException(PlatformMessages.OrganizationNotFound);
        var company = tenant.Companies.Where(c => c.IsActive).OrderBy(c => c.Id).FirstOrDefault();

        // A platform token: the organization comes from the support headers, never from the token.
        // The support session is a session of its own (FR-03.6), listed and revocable like any sign-in.
        var refreshToken = _tokens.GenerateRefreshToken();
        var refreshTokenEntity = RefreshToken.Create(user.Id, _tokens.HashToken(refreshToken), _clock.UtcNow.AddDays(1), _client.IpAddress, _client.UserAgent);
        var accessToken = _tokens.GenerateAccessToken(user, roles, permissions, null, refreshTokenEntity.SessionUuid);
        await _refreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<SupportSessionDto>.Success(
            new SupportSessionDto(accessToken, refreshToken, AccessTokenSeconds, tenant.Uuid, tenant.Name, company?.Uuid, handoff.Reason, handoff.AllowChanges),
            SupportMessages.SessionStarted);
    }
}
