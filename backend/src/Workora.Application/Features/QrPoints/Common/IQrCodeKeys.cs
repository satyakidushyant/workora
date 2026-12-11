namespace Workora.Application.Features.QrPoints.Common;

/// <summary>
/// The key each QR point's codes are signed with. Nothing secret is stored per point: the key is derived from an app-level secret,
/// the point's uuid and its key version, so a new display link (a new version) ends every code made before it.
/// </summary>
public interface IQrCodeKeys
{
    /// <summary>The code key of a point at a key version.</summary>
    /// <param name="pointUuid">The point's uuid.</param>
    /// <param name="keyVersion">The point's key version.</param>
    /// <returns>A 32-byte key.</returns>
    byte[] KeyFor(Guid pointUuid, int keyVersion);
}
