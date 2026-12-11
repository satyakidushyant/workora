using Workora.Domain.Entities;

namespace Workora.Application.Features.Branches.DTOs;

/// <summary>
/// Data transfer object representing a branch summary. <c>Id</c> and <c>CompanyId</c> are uuids (FR-AC.17).
/// </summary>
public record BranchDto(
    Guid Id,
    Guid CompanyId,
    string? CompanyName,
    string Name,
    string Code,
    string Location,
    string? Address,
    string Timezone,
    bool IsHeadOffice,
    bool IsActive,
    DateTimeOffset CreatedAt,
    string? State = null,
    decimal? Latitude = null,
    decimal? Longitude = null,
    int? GeofenceRadiusMeters = null)
{
    /// <summary>Maps a branch; its <see cref="Branch.Company"/> must be loaded.</summary>
    /// <param name="b">The branch.</param>
    /// <returns>The DTO.</returns>
    public static BranchDto From(Branch b) => new(b.Uuid, b.Company.Uuid, b.Company.Name, b.Name, b.Code, b.Location, b.Address, b.Timezone,
        b.IsHeadOffice, b.IsActive, b.CreatedAt, b.State, b.Latitude, b.Longitude, b.GeofenceRadiusMeters);
}
