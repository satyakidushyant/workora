using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Handlers;

/// <summary>
/// Handler for the <see cref="LoginCommand"/>. Authenticates user credentials and generates JWT access and refresh tokens.
/// </summary>
public class LoginCommandHandler : IRequestHandler<LoginCommand, ApiResponse<AuthResultDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPermissionRepository _permissionRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContextSetter _tenantContext;
    private readonly ITenantSnapshotProvider _tenantSnapshots;
    private readonly IAuditLogRepository _auditLogs;
    private readonly IClientInfo _client;
    private readonly ISignInAlerts _alerts;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoginCommandHandler"/> class.
    /// </summary>
    public LoginCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPermissionRepository permissionRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IRefreshTokenRepository refreshTokenRepository,
        IUnitOfWork unitOfWork,
        ITenantContextSetter tenantContext,
        ITenantSnapshotProvider tenantSnapshots,
        IAuditLogRepository auditLogs,
        IClientInfo client,
        ISignInAlerts alerts)
    {
        _alerts = alerts;
        _auditLogs = auditLogs;
        _client = client;
        _tenantContext = tenantContext;
        _tenantSnapshots = tenantSnapshots;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _permissionRepository = permissionRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Handles the login request by validating credentials and generating a JWT.
    /// </summary>
    /// <param name="request">The login command containing email and password.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An AuthResultDto containing the tokens.</returns>
    public async Task<ApiResponse<AuthResultDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // Sign-in runs before any tenant is known: look the user up across tenants (emails are globally unique).
        _tenantContext.SetSystem();

        EmailAddress emailAddress;
        try
        {
            emailAddress = EmailAddress.Create(request.Email?.Trim() ?? string.Empty);
        }
        catch (ArgumentException)
        {
            throw new UnauthorizedException(AuthMessages.InvalidCredentials);
        }

        var user = await _userRepository.GetByEmailAsync(emailAddress, cancellationToken);

        if (user == null)
        {
            await RecordAsync(emailAddress.Value, null, AuditLimits.SignInUnknownEmail, cancellationToken);
            throw new UnauthorizedException(AuthMessages.InvalidCredentials);
        }

        if (user.IsLockedOut)
        {
            await RecordAsync(emailAddress.Value, user, AuditLimits.SignInLocked, cancellationToken);
            throw new UnauthorizedException(AuthMessages.AccountLocked);
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.RecordFailedLogin();
            _userRepository.Update(user);
            if (user.IsLockedOut)
            {
                // This attempt locked the account: tell the organization's audit readers and the person.
                await _alerts.AccountLockedAsync(user, _client.IpAddress, _client.UserAgent, cancellationToken);
            }

            await RecordAsync(emailAddress.Value, user, AuditLimits.SignInWrongPassword, cancellationToken);
            throw new UnauthorizedException(AuthMessages.InvalidCredentials);
        }

        // A deactivated account may not sign in; checked after the password so the answer does not reveal the account.
        if (!user.IsActive)
        {
            await RecordAsync(emailAddress.Value, user, AuditLimits.SignInDeactivated, cancellationToken);
            throw new UnauthorizedException(AuthMessages.AccountDeactivated);
        }

        // Blocks users of suspended/cancelled tenants before anything is written.
        var assignedRoles = user.UserRoles.Where(ur => ur.Role != null).Select(ur => ur.Role.Name).ToList();
        TokenTenantClaims? tenantClaims;
        try
        {
            tenantClaims = await SessionTenantClaims.ResolveAsync(user, assignedRoles, _tenantSnapshots, null, false, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await RecordAsync(emailAddress.Value, user, AuditLimits.SignInBlocked, cancellationToken);
            throw;
        }

        user.ResetFailedLogin();
        _userRepository.Update(user);

        // Dynamically resolve roles from database
        var roles = user.UserRoles
            .Where(ur => ur.Role != null)
            .Select(ur => ur.Role.Name)
            .Distinct()
            .ToList();

        if (!roles.Any())
        {
            // A user without roles is a plain employee. Roles are never guessed from the email address.
            var defaultRole = await _roleRepository.GetByNameAsync(RoleNames.Employee, cancellationToken);

            if (defaultRole != null)
            {
                await _userRepository.AssignUserRolesAsync(user.Id, new[] { defaultRole.Id }, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                roles.Add(defaultRole.Name);
            }
            else
            {
                roles.Add(RoleNames.Employee);
            }
        }

        // Dynamically resolve permissions from database
        List<string> permissions;
        if (roles.Contains(RoleNames.SuperAdmin))
        {
            var allPermissions = await _permissionRepository.GetAllAsync(cancellationToken);
            permissions = allPermissions.Select(p => p.Code).Distinct().ToList();
        }
        else
        {
            var permissionsSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Use the user's own role records: role names are only unique per tenant, so a lookup by name
            // (this handler runs across all tenants) could pick another tenant's role.
            foreach (var rp in user.UserRoles
                         .Where(ur => ur.Role?.RolePermissions != null)
                         .SelectMany(ur => ur.Role.RolePermissions))
            {
                if (rp.Permission != null && !string.IsNullOrWhiteSpace(rp.Permission.Code))
                {
                    permissionsSet.Add(rp.Permission.Code);
                }
            }

            // A role assigned just above (default Employee role) is not loaded on the user yet.
            if (!user.UserRoles.Any(ur => ur.Role != null))
            {
                var employeeRole = await _roleRepository.GetByNameAsync(RoleNames.Employee, cancellationToken);
                foreach (var rp in employeeRole?.RolePermissions ?? Enumerable.Empty<RolePermission>())
                {
                    if (rp.Permission != null && !string.IsNullOrWhiteSpace(rp.Permission.Code))
                    {
                        permissionsSet.Add(rp.Permission.Code);
                    }
                }
            }

            // Always guarantee essential self-service authentication and ESS baseline permissions
            var basePermissions = new[]
            {
                PolicyNames.Auth.Me, PolicyNames.Auth.Logout, PolicyNames.Auth.ChangePassword, PolicyNames.Auth.Sessions, PolicyNames.Auth.LogoutAll,
                PolicyNames.Attendance.Self, PolicyNames.Attendance.View, "leave.self", PolicyNames.Leave.Apply, PolicyNames.Payroll.Self,
                PolicyNames.Holidays.View, "employees.self"
            };

            foreach (var bp in basePermissions)
            {
                permissionsSet.Add(bp);
            }

            permissions = permissionsSet.ToList();
        }

        var refreshTokenStr = _tokenService.GenerateRefreshToken();
        var hashedRefreshToken = _tokenService.HashToken(refreshTokenStr);

        // A sign-in starts a new session (FR-03.6); its uuid goes into the access token as the sid claim.
        var refreshTokenEntity = RefreshToken.Create(
            user.Id,
            hashedRefreshToken,
            DateTimeOffset.UtcNow.AddDays(7),
            _client.IpAddress,
            _client.UserAgent
        );
        var accessToken = _tokenService.GenerateAccessToken(user, roles, permissions, tenantClaims, refreshTokenEntity.SessionUuid);

        if (user.TenantId is { } userTenantId)
        {
            refreshTokenEntity.AssignTenant(userTenantId);
        }

        await _refreshTokenRepository.AddAsync(refreshTokenEntity, cancellationToken);
        await _auditLogs.AddSignInAsync(SignIn(user.Email.Value, user, true, AuditLimits.SignInOk), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<AuthResultDto>.Success(new AuthResultDto(accessToken, refreshTokenStr, 15 * 60));
    }

    private LoginAuditLog SignIn(string email, User? user, bool success, string details)
    {
        var entry = LoginAuditLog.Create(email, success, _client.IpAddress, _client.UserAgent, details, user?.Id);
        if (user?.TenantId is { } tenantId)
        {
            entry.AssignTenant(tenantId);
        }

        return entry;
    }

    /// <summary>Records a failed attempt (with the user's pending changes, such as the failed count) before the error is returned.</summary>
    private async Task RecordAsync(string email, User? user, string details, CancellationToken cancellationToken)
    {
        await _auditLogs.AddSignInAsync(SignIn(email, user, false, details), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
