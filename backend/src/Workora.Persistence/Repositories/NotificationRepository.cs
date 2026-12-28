using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for notifications.
/// </summary>
public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public NotificationRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<Notification> OfUser(int userId, bool unreadOnly)
    {
        var query = _dbContext.Set<Notification>().AsNoTracking().Where(n => n.UserId == userId);
        return unreadOnly ? query.Where(n => !n.IsRead) : query;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Notification>> GetUserNotificationsPagedAsync(int userId, int pageNumber, int pageSize, bool unreadOnly, CancellationToken cancellationToken = default)
    {
        return await OfUser(userId, unreadOnly)
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetUserNotificationsCountAsync(int userId, bool unreadOnly, CancellationToken cancellationToken = default)
    {
        return await OfUser(userId, unreadOnly).CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Notification?> GetForUserAsync(Guid uuid, int userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<Notification>().FirstOrDefaultAsync(n => n.Uuid == uuid && n.UserId == userId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task MarkAllAsReadAsync(int userId, DateTimeOffset at, CancellationToken cancellationToken = default)
    {
        await _dbContext.Set<Notification>()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, at), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetUserIdsOfEmployeesAsync(IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default)
    {
        if (employeeIds.Count == 0) return Array.Empty<int>();

        // The link is kept on both sides; either one is enough.
        var fromUsers = _dbContext.Set<User>()
            .Where(u => u.IsActive && u.EmployeeId != null && employeeIds.Contains(u.EmployeeId.Value))
            .Select(u => u.Id);
        var fromEmployees = _dbContext.Set<Employee>()
            .Where(e => employeeIds.Contains(e.Id) && e.UserId != null)
            .Select(e => e.UserId!.Value)
            .Where(id => _dbContext.Set<User>().Any(u => u.Id == id && u.IsActive));
        return await fromUsers.Union(fromEmployees).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetUserIdsWithPermissionAsync(string permission, int companyId, CancellationToken cancellationToken = default)
    {
        var access = _dbContext.Set<UserCompanyAccess>();
        return await _dbContext.Set<User>()
            .Where(u => u.IsActive
                        && u.UserRoles.Any(ur => ur.Role.RolePermissions.Any(rp => rp.Permission.Code == permission))
                        && (!access.Any(a => a.UserId == u.Id) || access.Any(a => a.UserId == u.Id && a.CompanyId == companyId)))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetUserIdsWithRoleAsync(int roleId, string permission, int companyId, CancellationToken cancellationToken = default)
    {
        var access = _dbContext.Set<UserCompanyAccess>();
        return await _dbContext.Set<User>()
            .Where(u => u.IsActive
                        && u.UserRoles.Any(ur => ur.RoleId == roleId)
                        && u.UserRoles.Any(ur => ur.Role.RolePermissions.Any(rp => rp.Permission.Code == permission))
                        && (!access.Any(a => a.UserId == u.Id) || access.Any(a => a.UserId == u.Id && a.CompanyId == companyId)))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserContact>> GetContactsAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0) return Array.Empty<UserContact>();
        var users = await _dbContext.Set<User>().Where(u => u.IsActive && userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Email, u.FirstName, u.LastName })
            .AsNoTracking().ToListAsync(cancellationToken);
        return users.Where(u => u.Email != null && !string.IsNullOrWhiteSpace(u.Email.Value))
            .Select(u => new UserContact(u.Id, u.Email.Value, $"{u.FirstName} {u.LastName}".Trim())).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserMobile>> GetMobilesAsync(IReadOnlyCollection<int> userIds, int companyId, CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0) return Array.Empty<UserMobile>();
        var rows = await _dbContext.Set<Employee>()
            .Where(e => e.IsActive && e.CompanyId == companyId && e.UserId != null && userIds.Contains(e.UserId.Value) && e.Phone != null && e.Phone != "")
            .Where(e => _dbContext.Set<User>().Any(u => u.Id == e.UserId && u.IsActive))
            .Select(e => new { UserId = e.UserId!.Value, Phone = e.Phone!, e.FirstName, e.LastName })
            .AsNoTracking().ToListAsync(cancellationToken);
        return rows.Select(r => new UserMobile(r.UserId, r.Phone, $"{r.FirstName} {r.LastName}".Trim())).ToList();
    }
}
