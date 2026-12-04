using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common.Settings;

/// <summary>Reads company settings from <c>system_settings</c>.</summary>
public sealed class CompanySettings : ICompanySettings
{
    private readonly IGenericRepository<SystemSetting> _settings;

    /// <summary>Initializes a new instance of the <see cref="CompanySettings"/> class.</summary>
    public CompanySettings(IGenericRepository<SystemSetting> settings) => _settings = settings;

    /// <inheritdoc />
    public async Task<decimal> GetAsync(int companyId, CompanySetting setting, CancellationToken cancellationToken = default)
    {
        var stored = await _settings.GetFirstOrDefaultAsync(s => s.CompanyId == companyId && s.Key == setting.Key, cancellationToken);
        return setting.Read(stored?.Value);
    }
}
