namespace Workora.Application.Features.QrPoints.Common;

/// <summary>A scanned code, read but not yet checked.</summary>
/// <param name="Uuid">The point the code claims to be from.</param>
/// <param name="Window">The 30-second window it claims to be from.</param>
/// <param name="Mac">The mac it carries.</param>
public sealed record QrCodeParts(Guid Uuid, long Window, byte[] Mac);
