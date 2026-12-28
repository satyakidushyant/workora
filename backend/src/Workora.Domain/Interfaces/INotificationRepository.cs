using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Repository interface for user notifications.
/// </summary>
public interface INotificationRepository : IRepository<Notification>
{
    /// <summary>
    /// Gets a page of a user's notifications, newest first.
    /// </summary>
    Task<IReadOnlyList<Notification>> GetUserNotificationsPagedAsync(int userId, int pageNumber, int pageSize, bool unreadOnly, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts a user's notifications.
    /// </summary>
    Task<int> GetUserNotificationsCountAsync(int userId, bool unreadOnly, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one notification when it belongs to the user.
    /// </summary>
    Task<Notification?> GetForUserAsync(Guid uuid, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks all of a user's notifications as read.
    /// </summary>
    Task MarkAllAsReadAsync(int userId, DateTimeOffset at, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the active sign-ins of the given employees (an employee without one is skipped).
    /// </summary>
    Task<IReadOnlyList<int>> GetUserIdsOfEmployeesAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the active users whose roles grant <paramref name="permission"/> and who may work in the company
    /// (a user with no company access rows works in every company of the tenant).
    /// </summary>
    Task<IReadOnlyList<int>> GetUserIdsWithPermissionAsync(string permission, int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the active users who hold the role, whose roles grant <paramref name="permission"/>, and who may work in the company.
    /// </summary>
    Task<IReadOnlyList<int>> GetUserIdsWithRoleAsync(int roleId, string permission, int companyId, CancellationToken cancellationToken = default);

    /// <summary>The email address and name of each of these users that is active.</summary>
    Task<IReadOnlyList<UserContact>> GetContactsAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default);

    /// <summary>The mobile number on the active employee record in this company of each of these active users that has one.</summary>
    Task<IReadOnlyList<UserMobile>> GetMobilesAsync(IReadOnlyCollection<int> userIds, int companyId, CancellationToken cancellationToken = default);
}

/// <summary>A user's email address and name.</summary>
public sealed record UserContact(int UserId, string Email, string Name);

/// <summary>The mobile number on a user's employee record in a company, as typed, and their name (FR-37.2).</summary>
public sealed record UserMobile(int UserId, string Phone, string Name);
