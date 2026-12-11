using System.Security.Cryptography;
using System.Text;

namespace Workora.Application.Common.Security;

/// <summary>
/// Keys of the form <c>&lt;start&gt;&lt;lookup&gt;_&lt;secret&gt;</c> for things that sign in without a person (attendance devices,
/// QR point screens). The lookup part finds the record; only a SHA-256 hash of the whole key is stored, compared in constant time.
/// </summary>
public static class PrefixedKeys
{
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    /// <summary>A new key, its lookup part and its hash.</summary>
    /// <param name="start">How the key starts, such as <c>wkd_</c>.</param>
    /// <param name="prefixLength">Length of the lookup part.</param>
    /// <param name="secretBytes">Random bytes in the secret part.</param>
    /// <returns>The key (shown once), its lookup part and its hash (both stored).</returns>
    public static (string Key, string Prefix, string Hash) Issue(string start, int prefixLength, int secretBytes)
    {
        var prefix = new string(Enumerable.Range(0, prefixLength).Select(_ => Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray());
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(secretBytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var key = $"{start}{prefix}_{secret}";
        return (key, prefix, Hash(key));
    }

    /// <summary>The lookup part of a well-formed key, or <c>null</c>.</summary>
    /// <param name="key">The key sent.</param>
    /// <param name="start">How the key must start.</param>
    /// <param name="prefixLength">Length of the lookup part.</param>
    /// <returns>The lookup part, or null.</returns>
    public static string? PrefixOf(string? key, string start, int prefixLength)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        key = key.Trim();
        var from = start.Length;
        if (!key.StartsWith(start, StringComparison.Ordinal) || key.Length <= from + prefixLength + 1 || key[from + prefixLength] != '_')
        {
            return null;
        }

        var prefix = key.Substring(from, prefixLength);
        return prefix.All(Alphabet.Contains) ? prefix : null;
    }

    /// <summary>Whether a key matches a stored hash, compared in constant time.</summary>
    /// <param name="key">The key sent.</param>
    /// <param name="storedHash">The stored hash.</param>
    /// <returns>True when they match.</returns>
    public static bool Matches(string key, string storedHash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Hash(key.Trim())), Encoding.ASCII.GetBytes(storedHash));

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
}
