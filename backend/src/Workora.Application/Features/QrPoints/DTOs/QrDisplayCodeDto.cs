namespace Workora.Application.Features.QrPoints.DTOs;

/// <summary>What the gate screen shows now.</summary>
/// <param name="PointName">The point name.</param>
/// <param name="BranchName">The point's branch, if any.</param>
/// <param name="CompanyName">The company.</param>
/// <param name="Code">The code to put in the QR image (as <c>c</c> in the portal's scan link).</param>
/// <param name="ExpiresAt">When the screen should show the next code.</param>
/// <param name="RefreshSeconds">Seconds to wait before asking again.</param>
public sealed record QrDisplayCodeDto(string PointName, string? BranchName, string CompanyName, string Code, DateTimeOffset ExpiresAt,
    int RefreshSeconds);
