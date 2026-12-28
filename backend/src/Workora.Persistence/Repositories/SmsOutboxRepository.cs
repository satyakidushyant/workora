using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <inheritdoc cref="ISmsOutboxRepository"/>
public class SmsOutboxRepository : GenericRepository<OutboundSms>, ISmsOutboxRepository
{
    public SmsOutboxRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<List<OutboundSms>> GetDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OutboundSms>()
            .Where(s => s.Status == SmsStatus.Pending && s.NextAttemptAt <= now)
            .OrderBy(s => s.NextAttemptAt).ThenBy(s => s.Id)
            .Take(take).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<OutboundSms?> GetForCompanyAsync(Guid uuid, int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OutboundSms>().FirstOrDefaultAsync(s => s.Uuid == uuid && s.CompanyId == companyId, cancellationToken);

    /// <inheritdoc />
    public async Task<(List<OutboundSms> Items, int Total)> GetPagedAsync(int companyId, SmsStatus? status, string? search, int pageNumber,
        int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Set<OutboundSms>().Where(s => s.CompanyId == companyId);
        if (status.HasValue) query = query.Where(s => s.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(s => EF.Functions.ILike(s.ToNumber, term) || EF.Functions.ILike(s.Title, term)
                || (s.ToName != null && EF.Functions.ILike(s.ToName, term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(s => s.QueuedAt).ThenByDescending(s => s.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<int> PurgeAsync(DateTimeOffset before, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OutboundSms>().Where(s => s.Status != SmsStatus.Pending && s.QueuedAt < before).ExecuteDeleteAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(int Employees, int WithNumber)> CountNumbersAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var phones = await _dbContext.Set<Employee>().Where(e => e.CompanyId == companyId && e.IsActive)
            .Select(e => e.Phone).AsNoTracking().ToListAsync(cancellationToken);
        return (phones.Count, phones.Count(p => !string.IsNullOrWhiteSpace(p)));
    }
}
