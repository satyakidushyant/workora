using Workora.Domain.Entities;

namespace Workora.Application.Features.QrPoints.DTOs;

/// <summary>A QR point, without its display key.</summary>
/// <param name="Uuid">The point's id in links.</param>
/// <param name="Name">The point name.</param>
/// <param name="BranchId">The branch's uuid, if the point is for one branch only.</param>
/// <param name="BranchName">The branch's name.</param>
/// <param name="KeyPrefix">The lookup part of the display key, to tell links apart.</param>
/// <param name="KeyIssuedAt">When the current display link was made.</param>
/// <param name="LastUsedAt">The latest check-in or check-out made by scanning it.</param>
/// <param name="IsActive">Whether the point is on.</param>
/// <param name="CreatedAt">When it was added.</param>
public sealed record QrPointDto(Guid Uuid, string Name, Guid? BranchId, string? BranchName, string KeyPrefix, DateTimeOffset KeyIssuedAt,
    DateTimeOffset? LastUsedAt, bool IsActive, DateTimeOffset CreatedAt)
{
    /// <summary>Maps a point (with its branch, when loaded).</summary>
    /// <param name="p">The point.</param>
    /// <param name="lastUsedAt">Its latest scan, if known.</param>
    /// <returns>The DTO.</returns>
    public static QrPointDto From(QrPoint p, DateTimeOffset? lastUsedAt = null) =>
        new(p.Uuid, p.Name, p.Branch?.Uuid, p.Branch?.Name, p.KeyPrefix, p.KeyIssuedAt, lastUsedAt, p.IsActive, p.CreatedAt);
}
