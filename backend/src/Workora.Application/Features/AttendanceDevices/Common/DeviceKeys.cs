using System.Security.Cryptography;
using System.Text;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.AttendanceDevices.Common;

/// <summary>
/// Device keys: <c>wkd_&lt;lookup&gt;_&lt;secret&gt;</c>. The lookup part finds the device; only a SHA-256 hash of the whole key is
/// stored, and it is compared in constant time.
/// </summary>
public static class DeviceKeys
{
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    /// <summary>A new key, its lookup part and its hash.</summary>
    public static (string Key, string Prefix, string Hash) Issue()
    {
        var prefix = new string(Enumerable.Range(0, AttendanceDeviceLimits.KeyPrefixLength)
            .Select(_ => Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray());
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(AttendanceDeviceLimits.KeySecretBytes))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var key = $"{AttendanceDeviceLimits.KeyStart}{prefix}_{secret}";
        return (key, prefix, Hash(key));
    }

    /// <summary>The lookup part of a well-formed key, or <c>null</c>.</summary>
    public static string? PrefixOf(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        key = key.Trim();
        var start = AttendanceDeviceLimits.KeyStart.Length;
        var length = AttendanceDeviceLimits.KeyPrefixLength;
        if (!key.StartsWith(AttendanceDeviceLimits.KeyStart, StringComparison.Ordinal) || key.Length <= start + length + 1 || key[start + length] != '_')
        {
            return null;
        }

        var prefix = key.Substring(start, length);
        return prefix.All(Alphabet.Contains) ? prefix : null;
    }

    /// <summary>Whether a key matches a stored hash.</summary>
    public static bool Matches(string key, string storedHash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(key.Trim())), Encoding.ASCII.GetBytes(storedHash));

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
}
