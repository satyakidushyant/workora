using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>The payroll approval chain and the steps taken on runs; the tenant filter and row-level security keep it to the caller's tenant.</summary>
public class PayrollApprovalRepository : IPayrollApprovalRepository
{
    private readonly AppDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="PayrollApprovalRepository"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public PayrollApprovalRepository(AppDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<List<PayrollApprovalLevel>> LevelsAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PayrollApprovalLevel>().Where(l => l.CompanyId == companyId).OrderBy(l => l.Level).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task ReplaceLevelsAsync(int companyId, IReadOnlyList<(string Name, int RoleId)> levels, CancellationToken cancellationToken = default)
    {
        var current = await LevelsAsync(companyId, cancellationToken);
        for (var i = 0; i < levels.Count; i++)
        {
            var existing = current.FirstOrDefault(l => l.Level == i + 1);
            if (existing != null) existing.Change(levels[i].Name, levels[i].RoleId);
            else await _dbContext.Set<PayrollApprovalLevel>().AddAsync(PayrollApprovalLevel.Create(companyId, i + 1, levels[i].Name, levels[i].RoleId), cancellationToken);
        }

        _dbContext.Set<PayrollApprovalLevel>().RemoveRange(current.Where(l => l.Level > levels.Count));
    }

    /// <inheritdoc />
    public async Task<List<PayrollApproverRole>> RolesWithPermissionAsync(string permission, CancellationToken cancellationToken = default) =>
        await _dbContext.Roles.AsNoTracking()
            .Where(r => r.IsActive && !r.IsPlatformRole && r.RolePermissions.Any(rp => rp.Permission.Code == permission))
            .OrderBy(r => r.Name)
            .Select(r => new PayrollApproverRole(r.Id, r.Name))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Dictionary<int, string>> RoleNamesAsync(IReadOnlyCollection<int> roleIds, CancellationToken cancellationToken = default) =>
        roleIds.Count == 0 ? new Dictionary<int, string>()
            : await _dbContext.Roles.AsNoTracking().Where(r => roleIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);

    /// <inheritdoc />
    public async Task<List<int>> RoleIdsOfUserAsync(int userId, CancellationToken cancellationToken = default) =>
        await _dbContext.UserRoles.AsNoTracking().Where(ur => ur.UserId == userId).Select(ur => ur.RoleId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<PayrollRunApprovalRow>> HistoryAsync(int payrollRunId, CancellationToken cancellationToken = default) =>
        await (from a in _dbContext.Set<PayrollRunApproval>().AsNoTracking()
               join u in _dbContext.Set<User>().IgnoreQueryFilters() on a.UserId equals u.Id into users
               from u in users.DefaultIfEmpty()
               where a.PayrollRunId == payrollRunId
               orderby a.ActedAt, a.Id
               select new PayrollRunApprovalRow(a.Round, a.Action, a.Level, a.LevelName, a.RoleId, a.UserId,
                   u == null ? "" : (u.FirstName + " " + u.LastName).Trim(), a.ActedAt, a.Comment))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(PayrollRunApproval approval, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PayrollRunApproval>().AddAsync(approval, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> IsRoleUsedAsync(int roleId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PayrollApprovalLevel>().AnyAsync(l => l.RoleId == roleId, cancellationToken);
}
