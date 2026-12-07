using Microsoft.EntityFrameworkCore;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;

namespace Workora.Persistence.Services;

/// <summary>
/// Reads the tenant list outside any tenant, for background jobs.
/// </summary>
public sealed class TenantDirectory : ITenantDirectory
{
    private readonly DbContextOptions<AppDbContext> _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantDirectory"/> class.
    /// </summary>
    public TenantDirectory(DbContextOptions<AppDbContext> options)
    {
        _options = options;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> GetRunningTenantIdsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = new AppDbContext(_options, SystemTenantContext.Instance);
        return await db.Tenants
            .AsNoTracking()
            .Where(t => t.Status == TenantStatus.Trial || t.Status == TenantStatus.Active || t.Status == TenantStatus.PastDue)
            .OrderBy(t => t.Id)
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);
    }
}
