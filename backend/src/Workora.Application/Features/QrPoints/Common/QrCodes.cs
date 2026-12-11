using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.QrPoints.Common;

/// <summary>
/// The codes a QR point shows: <c>&lt;point uuid, 22 characters base64url&gt;.&lt;window&gt;.&lt;mac&gt;</c>, where the window is
/// Unix seconds divided by <see cref="QrPointLimits.WindowSeconds"/> and the mac is the first <see cref="QrPointLimits.MacBytes"/>
/// bytes of HMAC-SHA256 over <c>"{uuid}.{window}"</c> (uuid in its lowercase 36-character form) with the point's code key, base64url.
/// Pure: no clock and no storage.
/// </summary>
public static class QrCodes
{
    private const char Separator = '.';

    /// <summary>The window a moment falls in.</summary>
    /// <param name="at">The moment.</param>
    /// <returns>Unix seconds divided by the window length.</returns>
    public static long WindowOf(DateTimeOffset at) => Math.DivRem(at.ToUnixTimeSeconds(), QrPointLimits.WindowSeconds, out var rest) - (rest < 0 ? 1 : 0);

    /// <summary>When a window ends and the screen shows the next code.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The first moment of the next window.</returns>
    public static DateTimeOffset EndOf(long window) => DateTimeOffset.FromUnixTimeSeconds((window + 1) * QrPointLimits.WindowSeconds);

    /// <summary>Whether a code's window is taken at <paramref name="now"/>: the current window or up to
    /// <see cref="QrPointLimits.AcceptedPastWindows"/> before it, never a later one.</summary>
    /// <param name="window">The code's window.</param>
    /// <param name="now">The server time.</param>
    /// <returns>True when the code is still good.</returns>
    public static bool IsCurrent(long window, DateTimeOffset now)
    {
        var current = WindowOf(now);
        return window <= current && window >= current - QrPointLimits.AcceptedPastWindows;
    }

    /// <summary>The code of a point for a window.</summary>
    /// <param name="pointUuid">The point's uuid.</param>
    /// <param name="window">The window.</param>
    /// <param name="key">The point's code key.</param>
    /// <returns>The code.</returns>
    public static string Make(Guid pointUuid, long window, byte[] key) =>
        string.Concat(Encode(pointUuid.ToByteArray(bigEndian: true)), Separator.ToString(), window.ToString(CultureInfo.InvariantCulture),
            Separator.ToString(), Encode(Mac(pointUuid, window, key)));

    /// <summary>The parts of a well-formed code, or null. Says nothing about whether it is genuine: see <see cref="IsGenuine"/>.</summary>
    /// <param name="code">The scanned code.</param>
    /// <returns>The point uuid, window and mac, or null.</returns>
    public static QrCodeParts? Read(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        code = code.Trim();
        if (code.Length > QrPointLimits.CodeMaxLength) return null;

        var parts = code.Split(Separator);
        if (parts.Length != 3) return null;

        var uuidBytes = Decode(parts[0], 16);
        if (uuidBytes == null) return null;

        var digits = parts[1];
        if (digits.Length is 0 or > QrPointLimits.MaxWindowDigits || !digits.All(char.IsAsciiDigit)
            || !long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var window)
            || window.ToString(CultureInfo.InvariantCulture) != digits)
        {
            return null;
        }

        var mac = Decode(parts[2], QrPointLimits.MacBytes);
        return mac == null ? null : new QrCodeParts(new Guid(uuidBytes, bigEndian: true), window, mac);
    }

    /// <summary>Whether a code was made with this key, compared in constant time.</summary>
    /// <param name="parts">The code's parts.</param>
    /// <param name="key">The point's code key.</param>
    /// <returns>True when the mac matches.</returns>
    public static bool IsGenuine(QrCodeParts parts, byte[] key) =>
        CryptographicOperations.FixedTimeEquals(parts.Mac, Mac(parts.Uuid, parts.Window, key));

    private static byte[] Mac(Guid pointUuid, long window, byte[] key)
    {
        var message = Encoding.ASCII.GetBytes(string.Concat(pointUuid.ToString("D"), Separator.ToString(), window.ToString(CultureInfo.InvariantCulture)));
        return HMACSHA256.HashData(key, message)[..QrPointLimits.MacBytes];
    }

    private static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    // Base64url without padding, and only its one canonical spelling, so each code has one form.
    private static byte[]? Decode(string text, int length)
    {
        if (text.Length != (length * 4 + 2) / 3 || !text.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) return null;
        var padded = text.Replace('-', '+').Replace('_', '/') + new string('=', (4 - text.Length % 4) % 4);
        var bytes = new byte[length];
        if (!Convert.TryFromBase64String(padded, bytes, out var written) || written != length) return null;
        return Encode(bytes) == text ? bytes : null;
    }
}
