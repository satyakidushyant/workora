using Workora.Application.Features.SystemSettings.Common;

namespace Workora.Application.Features.SystemSettings.DTOs;

/// <summary>One setting with the company's value.</summary>
public sealed record CompanySettingDto(string Key, string Label, string Description, string Unit, decimal Value, decimal DefaultValue,
    decimal Min, decimal Max, bool WholeNumber, bool IsDefault, bool IsSwitch = false, string? ZeroText = null)
{
    /// <summary>Maps a setting and its stored value (null when none is stored).</summary>
    public static CompanySettingDto From(CompanySetting s, string? stored)
    {
        var value = s.Read(stored);
        return new(s.Key, s.Label, s.Description, s.Unit, value, s.Default, s.Min, s.Max, s.WholeNumber, stored == null || value == s.Default, s.IsSwitch, s.ZeroText);
    }
}

/// <summary>A group of settings, e.g. Loans.</summary>
public sealed record CompanySettingGroupDto(string Name, IReadOnlyList<CompanySettingDto> Items);

/// <summary>The active company's settings and whether the caller may change them.</summary>
public sealed record CompanySettingsDto(IReadOnlyList<CompanySettingGroupDto> Groups, bool CanManage);

/// <summary>A new value for one setting; null puts it back to the default.</summary>
public sealed record CompanySettingValueDto(string Key, decimal? Value);
