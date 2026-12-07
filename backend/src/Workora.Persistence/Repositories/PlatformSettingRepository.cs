using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads and writes <c>platform_settings</c>.</summary>
public class PlatformSettingRepository : GenericRepository<PlatformSetting>, IPlatformSettingRepository
{
    /// <summary>Initializes a new instance of the <see cref="PlatformSettingRepository"/> class.</summary>
    public PlatformSettingRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> GetValuesAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.Set<PlatformSetting>().AsNoTracking().Where(s => s.Value != null)
            .Select(s => new { s.Key, s.Value }).ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.Key, r => r.Value!, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PlatformSetting>().AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<PlatformSetting?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PlatformSetting>().FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
}
