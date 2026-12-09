using System.Security.Cryptography;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.PlatformUsers.Commands;
using Workora.Application.Features.PlatformUsers.DTOs;
using Workora.Application.Features.PlatformUsers.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.PlatformUsers.Handlers;

/// <summary>
/// Workora staff accounts (FR-04.9), for SuperAdmins only (the controller's <c>superadmin.users</c> policy). Rules: one platform role
/// each; nobody changes or deactivates their own account here; there is always at least one active SuperAdmin. Changing a role or
/// deactivating signs the person out everywhere.
/// </summary>
public class PlatformUserHandlers :
    IRequestHandler<GetPlatformUsersQuery, ApiResponse<IReadOnlyList<PlatformUserDto>>>,
    IRequestHandler<InvitePlatformUserCommand, ApiResponse<PlatformUserDto>>,
    IRequestHandler<ChangePlatformUserRoleCommand, ApiResponse<PlatformUserDto>>,
    IRequestHandler<SetPlatformUserActiveCommand, ApiResponse<PlatformUserDto>>,
    IRequestHandler<ResendPlatformInvitationCommand, ApiResponse<PlatformUserDto>>
{
    private readonly IPlatformUserRepository _staff;
    private readonly IUserRepository _users;
    private readonly IPasswordResetTokenRepository _tokens;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokenService;
    private readonly IAppLinkBuilder _links;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    public PlatformUserHandlers(IPlatformUserRepository staff, IUserRepository users, IPasswordResetTokenRepository tokens, IPasswordHasher hasher,
        ITokenService tokenService, IAppLinkBuilder links, ICurrentUserService currentUser, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _staff = staff;
        _users = users;
        _tokens = tokens;
        _hasher = hasher;
        _tokenService = tokenService;
        _links = links;
        _currentUser = currentUser;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    public async Task<ApiResponse<IReadOnlyList<PlatformUserDto>>> Handle(GetPlatformUsersQuery request, CancellationToken cancellationToken)
    {
        var list = await _staff.ListAsync(request.Search, request.IsActive, cancellationToken);
        var open = await _staff.WithOpenInvitationAsync(list.Select(u => u.Id).ToList(), _clock.UtcNow, cancellationToken);
        return ApiResponse<IReadOnlyList<PlatformUserDto>>.Success(list.Select(u => Dto(u, open.Contains(u.Id))).ToList());
    }

    public async Task<ApiResponse<PlatformUserDto>> Handle(InvitePlatformUserCommand request, CancellationToken cancellationToken)
    {
        EmailAddress email;
        try
        {
            email = EmailAddress.Create(request.Email.Trim().ToLowerInvariant());
        }
        catch (ArgumentException)
        {
            return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.EmailInvalid);
        }

        if (await _staff.EmailTakenAsync(email, cancellationToken)) return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.EmailTaken);
        var role = await _staff.GetPlatformRoleAsync(request.Role, cancellationToken);
        if (role == null) return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.RoleInvalid);

        // No organization; the password is random until they set their own from the invitation.
        var user = User.Create(email, request.FirstName.Trim(), request.LastName.Trim(),
            _hasher.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));
        await _users.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _staff.SetRoleAsync(user, role, cancellationToken);
        await InviteAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _staff.GetAsync(user.Uuid, cancellationToken);
        return ApiResponse<PlatformUserDto>.Success(Dto(saved!, true), PlatformUserMessages.Invited);
    }

    public async Task<ApiResponse<PlatformUserDto>> Handle(ChangePlatformUserRoleCommand request, CancellationToken cancellationToken)
    {
        var (user, error) = await OtherAsync(request.Uuid, cancellationToken);
        if (user == null) return ApiResponse<PlatformUserDto>.Fail(error!);
        if (RoleOf(user) == request.Role) return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.AlreadyInRole);
        if (RoleOf(user) == RoleNames.SuperAdmin && user.IsActive && await _staff.CountOtherActiveSuperAdminsAsync(user.Id, cancellationToken) == 0)
        {
            return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.LastSuperAdmin);
        }

        var role = await _staff.GetPlatformRoleAsync(request.Role, cancellationToken);
        if (role == null) return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.RoleInvalid);
        await _staff.SetRoleAsync(user, role, cancellationToken);
        user.BumpSecurityVersion();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await ResultAsync(user.Uuid, PlatformUserMessages.RoleChanged, cancellationToken);
    }

    public async Task<ApiResponse<PlatformUserDto>> Handle(SetPlatformUserActiveCommand request, CancellationToken cancellationToken)
    {
        var (user, error) = await OtherAsync(request.Uuid, cancellationToken);
        if (user == null) return ApiResponse<PlatformUserDto>.Fail(error!);
        if (user.IsActive == request.Active)
        {
            return ApiResponse<PlatformUserDto>.Fail(request.Active ? PlatformUserMessages.AlreadyActive : PlatformUserMessages.AlreadyInactive);
        }

        if (request.Active)
        {
            user.Activate();
        }
        else
        {
            if (RoleOf(user) == RoleNames.SuperAdmin && await _staff.CountOtherActiveSuperAdminsAsync(user.Id, cancellationToken) == 0)
            {
                return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.LastSuperAdmin);
            }

            // Deactivate also signs them out everywhere.
            user.Deactivate();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await ResultAsync(user.Uuid, request.Active ? PlatformUserMessages.Activated : PlatformUserMessages.Deactivated, cancellationToken);
    }

    public async Task<ApiResponse<PlatformUserDto>> Handle(ResendPlatformInvitationCommand request, CancellationToken cancellationToken)
    {
        var (user, error) = await OtherAsync(request.Uuid, cancellationToken);
        if (user == null) return ApiResponse<PlatformUserDto>.Fail(error!);
        if (!user.IsActive) return ApiResponse<PlatformUserDto>.Fail(PlatformUserMessages.InactiveCannotBeInvited);

        await InviteAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await ResultAsync(user.Uuid, PlatformUserMessages.InvitationResent, cancellationToken);
    }

    /// <summary>A staff account other than the caller's own.</summary>
    private async Task<(User? User, string? Error)> OtherAsync(Guid uuid, CancellationToken cancellationToken)
    {
        var user = await _staff.GetAsync(uuid, cancellationToken);
        if (user == null) return (null, PlatformUserMessages.NotFound);
        return user.Uuid == _currentUser.UserId ? (null, PlatformUserMessages.NotYourself) : (user, null);
    }

    /// <summary>Stores an invitation link; the email goes out after the save (PasswordResetRequested).</summary>
    private async Task InviteAsync(User user, CancellationToken cancellationToken)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var link = _links.AdminSetPassword(raw, user.Email.Value);
        await _tokens.AddAsync(PasswordResetToken.Create(user.Id, _tokenService.HashToken(raw), _clock.UtcNow.Add(PlatformUserLimits.InvitationLifetime),
            user.Email.Value, link), cancellationToken);
    }

    private async Task<ApiResponse<PlatformUserDto>> ResultAsync(Guid uuid, string message, CancellationToken cancellationToken)
    {
        var user = await _staff.GetAsync(uuid, cancellationToken);
        var open = await _staff.WithOpenInvitationAsync(new[] { user!.Id }, _clock.UtcNow, cancellationToken);
        return ApiResponse<PlatformUserDto>.Success(Dto(user, open.Contains(user.Id)), message);
    }

    private static string RoleOf(User user) =>
        user.UserRoles.Select(ur => ur.Role).FirstOrDefault(r => r.IsPlatformRole)?.Name ?? string.Empty;

    private PlatformUserDto Dto(User u, bool invitationPending) => new(u.Uuid, u.Email.Value, u.FirstName, u.LastName, RoleOf(u), u.IsActive,
        invitationPending, u.IsLockedOut, u.Uuid == _currentUser.UserId, u.CreatedAt);
}
