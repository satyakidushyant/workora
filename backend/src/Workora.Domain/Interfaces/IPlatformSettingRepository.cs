using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Platform defaults of the company settings.</summary>
public interface IPlatformSettingRepository : IRepository<PlatformSetting>
{
    /// <summary>The platform values by key (case ignored); keys without a value are left out.</summary>
    Task<IReadOnlyDictionary<string, string>> GetValuesAsync(CancellationToken cancellationToken = default);

    /// <summary>The platform value of one setting, or null when none is stored.</summary>
    Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>The row of one setting, tracked for changes, or null.</summary>
    Task<PlatformSetting?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
}
