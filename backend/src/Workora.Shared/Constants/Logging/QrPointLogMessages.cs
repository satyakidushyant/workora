namespace Workora.Shared.Constants.Logging;

/// <summary>Log messages for QR points.</summary>
public static class QrPointLogMessages
{
    public const string KeyRejected = "QR point display key rejected (lookup part {Prefix})";
    public const string PointRefused = "QR point {PointId} refused: {Reason}";
    public const string SigningSecretMissing = "No QR code signing secret: set QrPunch:SigningSecret or the JWT secret";
}
