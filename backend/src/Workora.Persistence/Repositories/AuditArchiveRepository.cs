using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads and writes <c>audit_archives</c>.</summary>
public class AuditArchiveRepository : GenericRepository<AuditArchive>, IAuditArchiveRepository
{
    /// <summary>Initializes a new instance of the <see cref="AuditArchiveRepository"/> class.</summary>
    public AuditArchiveRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuditArchive>> GetAllAsync(int tenantId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AuditArchive>().AsNoTracking().Where(a => a.TenantId == tenantId)
            .OrderByDescending(a => a.PeriodYear).ThenByDescending(a => a.PeriodMonth).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<AuditArchive?> GetAsync(int tenantId, Guid uuid, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AuditArchive>().AsNoTracking().FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Uuid == uuid, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(int tenantId, int year, int month, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<AuditArchive>().AnyAsync(a => a.TenantId == tenantId && a.PeriodYear == year && a.PeriodMonth == month, cancellationToken);
}
