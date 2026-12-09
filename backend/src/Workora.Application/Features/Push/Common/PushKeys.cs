namespace Workora.Application.Features.Push.Common;

/// <summary>Checks the keys a browser subscribes with.</summary>
public static class PushKeys
{
    /// <summary>Decodes base64url (with or without padding); null when it is not.</summary>
    public static byte[]? FromBase64Url(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var s = value.Trim().TrimEnd('=').Replace('-', '+').Replace('_', '/');
        s += (s.Length % 4) switch { 2 => "==", 3 => "=", 0 => "", _ => "!" };
        try { return Convert.FromBase64String(s); }
        catch (FormatException) { return null; }
    }

    /// <summary>A P-256 public key (65 bytes starting with 4) and a 16-byte auth secret.</summary>
    public static bool Valid(string? p256dh, string? auth) =>
        FromBase64Url(p256dh) is { Length: Shared.Constants.Domain.PushLimits.PublicKeyBytes } key && key[0] == 4
        && FromBase64Url(auth) is { Length: Shared.Constants.Domain.PushLimits.AuthSecretBytes };
}
