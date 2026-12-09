using MediatR;
using Workora.Application.Features.PlatformUsers.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.PlatformUsers.Commands;

/// <summary>Creates a Workora staff account with one platform role and emails an invitation to set the password.</summary>
public sealed record InvitePlatformUserCommand(string Email, string FirstName, string LastName, string Role) : IRequest<ApiResponse<PlatformUserDto>>;

/// <summary>Gives a staff account another platform role.</summary>
public sealed record ChangePlatformUserRoleCommand(Guid Uuid, string Role) : IRequest<ApiResponse<PlatformUserDto>>;

/// <summary>Deactivates (<paramref name="Active"/> false) or reactivates a staff account.</summary>
public sealed record SetPlatformUserActiveCommand(Guid Uuid, bool Active) : IRequest<ApiResponse<PlatformUserDto>>;

/// <summary>Emails a new invitation link.</summary>
public sealed record ResendPlatformInvitationCommand(Guid Uuid) : IRequest<ApiResponse<PlatformUserDto>>;
