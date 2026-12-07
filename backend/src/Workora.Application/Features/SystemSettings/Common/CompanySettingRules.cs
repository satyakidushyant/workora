using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SystemSettings.Common;

/// <summary>Checks new setting values, for a company or for the platform, before anything is saved.</summary>
public static class CompanySettingRules
{
    /// <summary>
    /// Each value against its setting: known key, listed once, a whole number where needed and within bounds; for the platform also
    /// a setting that has a platform default. Returns the problems by key and the changes (null: back to the usual value).
    /// </summary>
    public static (List<FieldError> Errors, List<(CompanySetting Setting, decimal? Value)> Changes) Check(
        IEnumerable<CompanySettingValueDto>? values, bool platform)
    {
        var errors = new List<FieldError>();
        var changes = new List<(CompanySetting Setting, decimal? Value)>();
        foreach (var item in values ?? Array.Empty<CompanySettingValueDto>())
        {
            var setting = CompanySettingCatalog.Find(item.Key);
            var field = item.Key ?? string.Empty;
            if (setting == null) errors.Add(new(field, string.Format(SystemSettingMessages.UnknownFormat, field)));
            else if (platform && !setting.PlatformDefault) errors.Add(new(setting.Key, string.Format(SystemSettingMessages.NoPlatformDefaultFormat, setting.Label)));
            else if (changes.Any(c => c.Setting == setting)) errors.Add(new(setting.Key, string.Format(SystemSettingMessages.ListedTwiceFormat, setting.Label)));
            else if (item.Value is { } v && setting.WholeNumber && v != decimal.Truncate(v)) errors.Add(new(setting.Key, SystemSettingMessages.WholeNumber));
            else if (item.Value is { } w && !setting.Allows(w))
                errors.Add(new(setting.Key, setting.ZeroText == null
                    ? string.Format(SystemSettingMessages.RangeFormat, CompanySettingCatalog.Amount(setting.Min), CompanySettingCatalog.Amount(setting.Max))
                    : string.Format(SystemSettingMessages.RangeOrZeroFormat, setting.ZeroText.ToLowerInvariant(), CompanySettingCatalog.Amount(setting.Min), CompanySettingCatalog.Amount(setting.Max))));
            else changes.Add((setting, item.Value));
        }
        return (errors, changes);
    }
}
