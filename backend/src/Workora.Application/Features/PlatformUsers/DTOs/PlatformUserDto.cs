namespace Workora.Application.Features.PlatformUsers.DTOs;

/// <summary>
/// A Workora staff account. <see cref="InvitationPending"/>: an invitation (or reset) link is still open, so they may not have set a
/// password yet. <see cref="IsYou"/>: the caller's own account, which they cannot change here.
/// </summary>
public sealed record PlatformUserDto(Guid Uuid, string Email, string FirstName, string LastName, string Role, bool IsActive,
    bool InvitationPending, bool IsLockedOut, bool IsYou, DateTimeOffset CreatedAt);
