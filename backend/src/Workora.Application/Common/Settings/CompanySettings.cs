using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common.Settings;

/// <summary>Reads company settings from <c>system_settings</c>, falling back to the platform default and then the built-in one.</summary>
public sealed class CompanySettings : ICompanySettings
{
    private readonly IGenericRepository<SystemSetting> _settings;
    private readonly IPlatformSettingRepository _platform;

    /// <summary>Initializes a new instance of the <see cref="CompanySettings"/> class.</summary>
    public CompanySettings(IGenericRepository<SystemSetting> settings, IPlatformSettingRepository platform)
    {
        _settings = settings;
        _platform = platform;
    }

    /// <inheritdoc />
    public async Task<decimal> GetAsync(int companyId, CompanySetting setting, CancellationToken cancellationToken = default)
    {
        var stored = await _settings.GetFirstOrDefaultAsync(s => s.CompanyId == companyId && s.Key == setting.Key, cancellationToken);
        if (setting.TryRead(stored?.Value, out var own)) return own;
        return setting.PlatformDefault ? setting.Usual(await _platform.GetValueAsync(setting.Key, cancellationToken)) : setting.Default;
    }
}
