using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A platform default for one company setting, set by Workora staff. A company that has not chosen its own value uses it;
/// with no value the setting's built-in default applies. Not tenant data: one row per setting key for the whole platform.
/// </summary>
public class PlatformSetting : AuditableEntity
{
    /// <summary>Gets the setting key, e.g. <c>payroll.overtimeRate</c>.</summary>
    public string Key { get; private set; } = null!;

    /// <summary>Gets the platform value as stored, or null when the built-in default applies.</summary>
    public string? Value { get; private set; }

    private PlatformSetting() { }

    /// <summary>Creates the platform value of a setting.</summary>
    public static PlatformSetting Create(string key, string? value) => new() { Key = key, Value = value, IsActive = true };

    /// <summary>Changes the platform value; null goes back to the built-in default.</summary>
    public void Change(string? value) => Value = value;
}
