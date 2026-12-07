using Workora.Application.Features.SystemSettings.Common;

namespace Workora.Application.Common.Interfaces;

/// <summary>Reads a company's settings; a company without a stored value gets the platform default, else the setting's built-in one.</summary>
public interface ICompanySettings
{
    /// <summary>The company's value of <paramref name="setting"/>.</summary>
    Task<decimal> GetAsync(int companyId, CompanySetting setting, CancellationToken cancellationToken = default);
}
