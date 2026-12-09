using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;

namespace Workora.Persistence.Repositories;

/// <inheritdoc cref="IPlatformUserRepository"/>
/// <remarks>Staff accounts have no tenant, so the tenant filter is set aside and <c>tenant_id IS NULL</c> is required instead.</remarks>
public class PlatformUserRepository : IPlatformUserRepository
{
    private readonly AppDbContext _db;

    public PlatformUserRepository(AppDbContext db) => _db = db;

    private IQueryable<User> Staff() => _db.Users
        .IgnoreQueryFilters([QueryFilters.Tenant])
        .Where(u => u.TenantId == null && u.UserRoles.Any(ur => ur.Role.IsPlatformRole));

    public async Task<IReadOnlyList<User>> ListAsync(string? search, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = Staff().Include(u => u.UserRoles).ThenInclude(ur => ur.Role).AsQueryable();
        if (isActive.HasValue) query = query.Where(u => u.IsActive == isActive.Value);
        var list = await query.OrderBy(u => u.FirstName).ThenBy(u => u.LastName).AsNoTracking().ToListAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(search)) return list;

        // Workora has a handful of staff, and the email is a value object EF cannot search as text: match in memory.
        var term = search.Trim();
        return list.Where(u => u.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase) || u.LastName.Contains(term, StringComparison.OrdinalIgnoreCase)
            || u.Email.Value.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public Task<User?> GetAsync(Guid uuid, CancellationToken cancellationToken = default) =>
        Staff().Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.Uuid == uuid, cancellationToken);

    public async Task<bool> EmailTakenAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        // Any case, any organization, deleted accounts too (the unique index counts them).
        var lower = email.Value.ToLowerInvariant();
        return await _db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM users WHERE lower(email) = {lower}")
            .SingleAsync(cancellationToken) > 0;
    }

    public Task<int> CountOtherActiveSuperAdminsAsync(int excludeUserId, CancellationToken cancellationToken = default) =>
        Staff().CountAsync(u => u.Id != excludeUserId && u.IsActive && u.UserRoles.Any(ur => ur.Role.Name == RoleNames.SuperAdmin), cancellationToken);

    public async Task<HashSet<int>> WithOpenInvitationAsync(IReadOnlyCollection<int> userIds, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0) return new HashSet<int>();
        var ids = await _db.Set<PasswordResetToken>().IgnoreQueryFilters([QueryFilters.Tenant])
            .Where(t => userIds.Contains(t.UserId) && !t.IsUsed && t.ExpiresAt > now)
            .Select(t => t.UserId).Distinct().ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    public Task<Role?> GetPlatformRoleAsync(string name, CancellationToken cancellationToken = default) =>
        _db.Roles.IgnoreQueryFilters([QueryFilters.Tenant]).FirstOrDefaultAsync(r => r.IsPlatformRole && r.Name == name, cancellationToken);

    public async Task SetRoleAsync(User user, Role role, CancellationToken cancellationToken = default)
    {
        var current = await _db.UserRoles.Where(ur => ur.UserId == user.Id).ToListAsync(cancellationToken);
        _db.UserRoles.RemoveRange(current.Where(ur => ur.RoleId != role.Id));
        if (current.All(ur => ur.RoleId != role.Id))
        {
            await _db.UserRoles.AddAsync(UserRole.Create(user.Id, role.Id), cancellationToken);
        }
    }
}
