using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for <see cref="AuditLog"/> and <see cref="LoginAuditLog"/>.
/// </summary>
public class AuditLogRepository : GenericRepository<AuditLog>, IAuditLogRepository
{
    /// <inheritdoc />
    public AuditLogRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<AuditLog> Query(int tenantId, AuditLogFilter f)
    {
        var query = _dbContext.Set<AuditLog>().AsNoTracking().Where(a => a.TenantId == tenantId);
        if (f.From.HasValue) query = query.Where(a => a.Timestamp >= f.From.Value);
        if (f.To.HasValue) query = query.Where(a => a.Timestamp < f.To.Value);
        if (!string.IsNullOrWhiteSpace(f.EntityName)) query = query.Where(a => a.EntityName == f.EntityName);
        if (f.ExceptEntityNames is { Count: > 0 } except) query = query.Where(a => !except.Contains(a.EntityName));
        if (!string.IsNullOrWhiteSpace(f.EntityId)) query = query.Where(a => a.EntityId == f.EntityId);
        if (!string.IsNullOrWhiteSpace(f.Action)) query = query.Where(a => a.Action == f.Action);
        if (f.UserId.HasValue) query = query.Where(a => a.UserId == f.UserId);
        if (f.CompanyId.HasValue) query = query.Where(a => a.CompanyId == f.CompanyId || a.CompanyId == null);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var term = $"%{f.Search.Trim()}%";
            query = query.Where(a => EF.Functions.ILike(a.ActorEmail ?? "", term) || EF.Functions.ILike(a.EntityName, term)
                || EF.Functions.ILike(a.EntityId ?? "", term) || EF.Functions.ILike(a.NewValues ?? "", term) || EF.Functions.ILike(a.OldValues ?? "", term));
        }
        return query;
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetPagedAsync(int tenantId, AuditLogFilter filter, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = Query(tenantId, filter);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(a => a.Timestamp).ThenByDescending(a => a.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetForExportAsync(int tenantId, AuditLogFilter filter, int max,
        CancellationToken cancellationToken = default)
    {
        var query = Query(tenantId, filter);
        var total = await query.CountAsync(cancellationToken);
        if (total > max) return (Array.Empty<AuditLog>(), total);
        return (await query.OrderByDescending(a => a.Timestamp).ThenByDescending(a => a.Id).ToListAsync(cancellationToken), total);
    }

    /// <inheritdoc />
    public async Task<AuditLog?> GetAsync(int tenantId, int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AuditLog>().AsNoTracking().FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<string> EntityNames, IReadOnlyList<string> Actions, IReadOnlyList<(int Id, string Email)> Users)> GetOptionsAsync(
        int tenantId, CancellationToken cancellationToken = default)
    {
        var rows = _dbContext.Set<AuditLog>().AsNoTracking().Where(a => a.TenantId == tenantId);
        var names = await rows.Select(a => a.EntityName).Distinct().OrderBy(n => n).ToListAsync(cancellationToken);
        var actions = await rows.Select(a => a.Action).Distinct().OrderBy(n => n).ToListAsync(cancellationToken);
        var users = await rows.Where(a => a.UserId != null && a.ActorEmail != null)
            .GroupBy(a => a.UserId!.Value).Select(g => new { Id = g.Key, Email = g.Max(a => a.ActorEmail)! })
            .OrderBy(u => u.Email).ToListAsync(cancellationToken);
        return (names, actions, users.Select(u => (u.Id, u.Email)).ToList());
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<LoginAuditLog> Items, int TotalCount, int Failed)> GetSignInsPagedAsync(int tenantId, DateTimeOffset? from,
        DateTimeOffset? to, bool? success, string? search, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<LoginAuditLog>().AsNoTracking().Where(l => l.TenantId == tenantId);
        if (from.HasValue) query = query.Where(l => l.CreatedAt >= from.Value);
        if (to.HasValue) query = query.Where(l => l.CreatedAt < to.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(l => EF.Functions.ILike(l.Email, term) || EF.Functions.ILike(l.IpAddress, term));
        }

        var failed = await query.CountAsync(l => !l.IsSuccess, cancellationToken);
        if (success.HasValue) query = query.Where(l => l.IsSuccess == success.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total, failed);
    }

    /// <inheritdoc />
    public async Task AddSignInAsync(LoginAuditLog entry, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<LoginAuditLog>().AddAsync(entry, cancellationToken);

    /// <inheritdoc />
    public async Task<DateTimeOffset?> GetOldestAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.Set<AuditLog>().AsNoTracking().Where(a => a.TenantId == tenantId)
            .MinAsync(a => (DateTimeOffset?)a.Timestamp, cancellationToken);
        var signIn = await _dbContext.Set<LoginAuditLog>().AsNoTracking().Where(l => l.TenantId == tenantId)
            .MinAsync(l => (DateTimeOffset?)l.CreatedAt, cancellationToken);
        return entry == null ? signIn : signIn == null || entry < signIn ? entry : signIn;
    }

    /// <inheritdoc />
    public async Task<(int Entries, int SignIns)> CountBetweenAsync(int tenantId, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken = default) =>
        (await _dbContext.Set<AuditLog>().AsNoTracking().CountAsync(a => a.TenantId == tenantId && a.Timestamp >= from && a.Timestamp < to, cancellationToken),
         await _dbContext.Set<LoginAuditLog>().AsNoTracking().CountAsync(l => l.TenantId == tenantId && l.CreatedAt >= from && l.CreatedAt < to, cancellationToken));

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuditLog>> GetEntryBatchAsync(int tenantId, DateTimeOffset from, DateTimeOffset to, int afterId, int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AuditLog>().AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.Timestamp >= from && a.Timestamp < to && a.Id > afterId)
            .OrderBy(a => a.Id).Take(take).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<LoginAuditLog>> GetSignInBatchAsync(int tenantId, DateTimeOffset from, DateTimeOffset to, int afterId, int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<LoginAuditLog>().AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.CreatedAt >= from && l.CreatedAt < to && l.Id > afterId)
            .OrderBy(l => l.Id).Take(take).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(int Entries, int SignIns)> DeleteArchivedAsync(int tenantId, DateTimeOffset from, DateTimeOffset to, int maxEntryId,
        int maxSignInId, CancellationToken cancellationToken = default) =>
        (await _dbContext.Set<AuditLog>()
            .Where(a => a.TenantId == tenantId && a.Timestamp >= from && a.Timestamp < to && a.Id <= maxEntryId).ExecuteDeleteAsync(cancellationToken),
         await _dbContext.Set<LoginAuditLog>()
            .Where(l => l.TenantId == tenantId && l.CreatedAt >= from && l.CreatedAt < to && l.Id <= maxSignInId).ExecuteDeleteAsync(cancellationToken));

    /// <inheritdoc />
    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetByActionsPagedAsync(
        int tenantId,
        IReadOnlyCollection<string> actions,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<AuditLog>()
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId && actions.Contains(a.Action));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((Math.Max(1, pageNumber) - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }
}
