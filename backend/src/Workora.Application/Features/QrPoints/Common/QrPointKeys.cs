using Workora.Application.Common.Security;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.QrPoints.Common;

/// <summary>
/// Display keys of QR points: <c>wkq_&lt;lookup&gt;_&lt;secret&gt;</c>. Only the lookup part and a SHA-256 hash of the whole key are
/// stored (see <see cref="PrefixedKeys"/>).
/// </summary>
public static class QrPointKeys
{
    /// <summary>A new display key, its lookup part and its hash.</summary>
    /// <returns>The key (shown once), its lookup part and hash.</returns>
    public static (string Key, string Prefix, string Hash) Issue() =>
        PrefixedKeys.Issue(QrPointLimits.KeyStart, QrPointLimits.KeyPrefixLength, QrPointLimits.KeySecretBytes);

    /// <summary>The lookup part of a well-formed display key, or <c>null</c>.</summary>
    /// <param name="key">The key sent.</param>
    /// <returns>The lookup part, or null.</returns>
    public static string? PrefixOf(string? key) => PrefixedKeys.PrefixOf(key, QrPointLimits.KeyStart, QrPointLimits.KeyPrefixLength);

    /// <summary>Whether a display key matches a stored hash.</summary>
    /// <param name="key">The key sent.</param>
    /// <param name="storedHash">The stored hash.</param>
    /// <returns>True when they match.</returns>
    public static bool Matches(string key, string storedHash) => PrefixedKeys.Matches(key, storedHash);
}
