using Workora.Application.Common.Security;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.AttendanceDevices.Common;

/// <summary>
/// Device keys: <c>wkd_&lt;lookup&gt;_&lt;secret&gt;</c>. The lookup part finds the device; only a SHA-256 hash of the whole key is
/// stored, and it is compared in constant time (see <see cref="PrefixedKeys"/>).
/// </summary>
public static class DeviceKeys
{
    /// <summary>A new key, its lookup part and its hash.</summary>
    public static (string Key, string Prefix, string Hash) Issue() =>
        PrefixedKeys.Issue(AttendanceDeviceLimits.KeyStart, AttendanceDeviceLimits.KeyPrefixLength, AttendanceDeviceLimits.KeySecretBytes);

    /// <summary>The lookup part of a well-formed key, or <c>null</c>.</summary>
    public static string? PrefixOf(string? key) => PrefixedKeys.PrefixOf(key, AttendanceDeviceLimits.KeyStart, AttendanceDeviceLimits.KeyPrefixLength);

    /// <summary>Whether a key matches a stored hash.</summary>
    public static bool Matches(string key, string storedHash) => PrefixedKeys.Matches(key, storedHash);
}
