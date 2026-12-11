using System.Security.Cryptography;
using System.Text;
using Workora.Application.Features.QrPoints.Common;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Logging;

namespace Workora.Infrastructure.Security;

/// <summary>
/// Derives each QR point's code key with HMAC-SHA256: an app-level key (HMAC of <see cref="QrCodeKeySettings.DerivationLabel"/> under
/// <c>QrPunch:SigningSecret</c>, or the JWT secret when that is not set) keys an HMAC of <c>"{uuid}:{keyVersion}"</c>. Nothing secret is
/// stored per point; a new display link raises the version and so ends the old codes. Changing the app secret ends every code, which
/// lasts at most a minute anyway.
/// </summary>
public sealed class QrCodeKeys : IQrCodeKeys
{
    private readonly byte[]? _appKey;

    /// <summary>Initializes a new instance of the <see cref="QrCodeKeys"/> class.</summary>
    /// <param name="secret">The QR signing secret or, failing that, the JWT secret.</param>
    public QrCodeKeys(string? secret)
    {
        _appKey = string.IsNullOrEmpty(secret)
            ? null
            : HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(QrCodeKeySettings.DerivationLabel));
    }

    /// <inheritdoc />
    public byte[] KeyFor(Guid pointUuid, int keyVersion)
    {
        if (_appKey == null) throw new InvalidOperationException(QrPointLogMessages.SigningSecretMissing);
        return HMACSHA256.HashData(_appKey, Encoding.UTF8.GetBytes($"{pointUuid:D}:{keyVersion}"));
    }
}
