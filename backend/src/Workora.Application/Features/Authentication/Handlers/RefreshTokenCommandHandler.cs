using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Handlers;

/// <summary>
/// Handler for the <see cref="RefreshTokenCommand"/>. Generates new access and refresh tokens preserving roles and permissions.
/// </summary>
public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, ApiResponse<AuthResultDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContextSetter _tenantContext;
    private readonly ITenantSnapshotProvider _tenantSnapshots;
    private readonly IClientInfo _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="RefreshTokenCommandHandler"/> class.
    /// </summary>
    public RefreshTokenCommandHandler(
        IUserRepository userRepository,
        IPermissionRepository permissionRepository,
        ITokenService tokenService,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        ITenantContextSetter tenantContext,
        ITenantSnapshotProvider tenantSnapshots,
        IClientInfo client)
    {
        _client = client;
        _tenantContext = tenantContext;
        _tenantSnapshots = tenantSnapshots;
        _userRepository = userRepository;
        _permissionRepository = permissionRepository;
        _tokenService = tokenService;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Handles the token refresh request.
    /// </summary>
    /// <param name="request">The refresh token command.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A new AuthResultDto containing fresh tokens.</returns>
    public async Task<ApiResponse<AuthResultDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        // The refresh call carries no valid access token, so the tenant comes from the stored token's user.
        _tenantContext.SetSystem();

        var hashedToken = _tokenService.HashToken(request.RefreshToken);
        var existingToken = await _refreshTokenRepository.GetByTokenHashAsync(hashedToken, cancellationToken);

        if (existingToken == null || !existingToken.IsActiveToken)
        {
            throw new UnauthorizedException(AuthMessages.InvalidToken);
        }

        var user = await _userRepository.GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedException(UserMessages.NotFound);
        }

        // Dynamically resolve roles and permissions
        var roles = user.UserRoles
            .Where(ur => ur.Role != null)
            .Select(ur => ur.Role.Name)
            .Distinct()
            .ToList();

        if (!roles.Any())
        {
            roles.Add(RoleNames.Employee);
        }

        List<string> permissions;
        if (roles.Contains(RoleNames.SuperAdmin))
        {
            var allPermissions = await _permissionRepository.GetAllAsync(cancellationToken);
            permissions = allPermissions.Select(p => p.Code).Distinct().ToList();
        }
        else
        {
            permissions = user.UserRoles
                .Where(ur => ur.Role != null)
                .SelectMany(ur => ur.Role.RolePermissions)
                .Where(rp => rp.Permission != null)
                .Select(rp => rp.Permission.Code)
                .Distinct()
                .ToList();
        }

        // Re-checks the tenant and company access on every refresh, so a suspension or a removed company
        // takes effect within one access-token lifetime.
        var tenantClaims = await SessionTenantClaims.ResolveAsync(
            user, roles, _tenantSnapshots, request.CompanyUuid, request.RequireCompany, cancellationToken);

        var newRefreshTokenStr = _tokenService.GenerateRefreshToken();
        var newHashedRefreshToken = _tokenService.HashToken(newRefreshTokenStr);

        // Revokes the old token; the new one stays in the same session (FR-03.6), also on a company switch.
        var newRefreshTokenEntity = existingToken.Rotate(
            newHashedRefreshToken,
            DateTimeOffset.UtcNow.AddDays(7),
            _client.IpAddress,
            _client.UserAgent
        );
        _refreshTokenRepository.Update(existingToken);

        var accessToken = _tokenService.GenerateAccessToken(user, roles, permissions, tenantClaims, newRefreshTokenEntity.SessionUuid);

        if (user.TenantId is { } userTenantId)
        {
            newRefreshTokenEntity.AssignTenant(userTenantId);
        }

        await _refreshTokenRepository.AddAsync(newRefreshTokenEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<AuthResultDto>.Success(new AuthResultDto(accessToken, newRefreshTokenStr, 15 * 60));
    }
}
