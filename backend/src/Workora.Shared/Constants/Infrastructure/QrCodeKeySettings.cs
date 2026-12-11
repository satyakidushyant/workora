namespace Workora.Shared.Constants.Infrastructure;

/// <summary>Where the secret that QR point codes are signed with comes from (FR-17.6).</summary>
public static class QrCodeKeySettings
{
    /// <summary>A secret only for QR codes. Optional: without it the JWT secret is used, with its own derivation label.</summary>
    public const string SigningSecret = "QrPunch:SigningSecret";

    /// <summary>The JWT secret, the fallback.</summary>
    public const string JwtSecret = ApiHostSettings.JwtSection + ":Secret";

    /// <summary>Label the app-level QR key is derived under, so it never equals a key used for anything else.</summary>
    public const string DerivationLabel = "workora:qr-punch:code-key:v1";
}
