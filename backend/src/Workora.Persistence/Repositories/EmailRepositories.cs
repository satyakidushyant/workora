using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Repository implementation for <see cref="OutboundEmail"/>.</summary>
public class EmailOutboxRepository : GenericRepository<OutboundEmail>, IEmailOutboxRepository
{
    /// <inheritdoc />
    public EmailOutboxRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<OutboundEmail>> GetDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OutboundEmail>()
            .Where(e => e.Status == EmailStatus.Pending && e.NextAttemptAt <= now)
            .OrderBy(e => e.NextAttemptAt).ThenBy(e => e.Id)
            .Take(take).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<OutboundEmail?> GetForCompanyAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OutboundEmail>().FirstOrDefaultAsync(e => e.Uuid == uuid && e.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<(List<OutboundEmail> Items, int Total)> GetPagedAsync(int companyId, EmailStatus? status, string? search, int pageNumber,
        int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<OutboundEmail>().Where(e => e.CompanyId == companyId);
        if (status.HasValue) query = query.Where(e => e.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(e => EF.Functions.ILike(e.ToAddress, term) || EF.Functions.ILike(e.Subject, term)
                || (e.ToName != null && EF.Functions.ILike(e.ToName, term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(e => e.QueuedAt).ThenByDescending(e => e.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<int> PurgeAsync(DateTimeOffset before, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OutboundEmail>().Where(e => e.Status != EmailStatus.Pending && e.QueuedAt < before).ExecuteDeleteAsync(cancellationToken);
}

/// <summary>Repository implementation for <see cref="EmailTemplate"/>.</summary>
public class EmailTemplateRepository : GenericRepository<EmailTemplate>, IEmailTemplateRepository
{
    /// <inheritdoc />
    public EmailTemplateRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<EmailTemplate?> GetAsync(int companyId, EmailKind kind, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmailTemplate>().FirstOrDefaultAsync(t => t.CompanyId == companyId && t.Kind == kind, cancellationToken);

    /// <inheritdoc />
    public async Task<List<EmailTemplate>> ListAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<EmailTemplate>().Where(t => t.CompanyId == companyId).AsNoTracking().ToListAsync(cancellationToken);
}
