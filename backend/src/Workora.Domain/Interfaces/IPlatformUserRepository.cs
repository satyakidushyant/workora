using Workora.Domain.Entities;
using Workora.Domain.ValueObjects;

namespace Workora.Domain.Interfaces;

/// <summary>Workora staff accounts: users without an organization that hold a platform role (FR-04.9).</summary>
public interface IPlatformUserRepository
{
    /// <summary>Staff accounts with their roles, matching the search (name or email) and state, by name.</summary>
    Task<IReadOnlyList<User>> ListAsync(string? search, bool? isActive, CancellationToken cancellationToken = default);

    /// <summary>One staff account with its roles, for changing.</summary>
    Task<User?> GetAsync(Guid uuid, CancellationToken cancellationToken = default);

    /// <summary>True when any account, in Workora or an organization, deleted or not, has the email in any letter case.</summary>
    Task<bool> EmailTakenAsync(EmailAddress email, CancellationToken cancellationToken = default);

    /// <summary>Active SuperAdmins other than <paramref name="excludeUserId"/>.</summary>
    Task<int> CountOtherActiveSuperAdminsAsync(int excludeUserId, CancellationToken cancellationToken = default);

    /// <summary>Of the given users, those with an unused invitation or reset link that has not expired.</summary>
    Task<HashSet<int>> WithOpenInvitationAsync(IReadOnlyCollection<int> userIds, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>A platform role by name.</summary>
    Task<Role?> GetPlatformRoleAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Gives the user exactly this role.</summary>
    Task SetRoleAsync(User user, Role role, CancellationToken cancellationToken = default);
}
