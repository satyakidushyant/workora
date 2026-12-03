using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Assets;

/// <summary>Who has an asset now.</summary>
public record AssetHolderDto(int EmployeeId, string EmployeeCode, string EmployeeName, DateOnly Since);

/// <summary>An asset in the list.</summary>
public record AssetDto(
    int Id,
    string Name,
    string AssetTag,
    string? SerialNumber,
    string Category,
    AssetStatus Status,
    decimal? PurchaseCost,
    DateOnly? PurchaseDate,
    string? Notes,
    AssetHolderDto? Holder,
    DateTimeOffset CreatedAt)
{
    /// <summary>Maps an asset loaded with its open hand-over.</summary>
    public static AssetDto From(Asset a)
    {
        var current = a.CurrentAssignment;
        return new AssetDto(a.Id, a.Name, a.AssetTag, a.SerialNumber, a.Category, a.Status, a.PurchaseCost, a.PurchaseDate, a.Notes,
            current == null ? null : new AssetHolderDto(current.EmployeeId, current.Employee?.EmployeeCode ?? string.Empty,
                AssetAssignmentDto.NameOf(current.Employee), current.AssignedDate),
            a.CreatedAt);
    }
}

/// <summary>One hand-over of an asset.</summary>
public record AssetAssignmentDto(int Id, int EmployeeId, string EmployeeCode, string EmployeeName, DateOnly AssignedDate,
    DateOnly? ReturnedDate, string? Notes, string? ReturnCondition)
{
    /// <summary>Maps a hand-over loaded with its employee.</summary>
    public static AssetAssignmentDto From(AssetAssignment x) => new(x.Id, x.EmployeeId, x.Employee?.EmployeeCode ?? string.Empty,
        NameOf(x.Employee), x.AssignedDate, x.ReturnedDate, x.Notes, x.ReturnCondition);

    internal static string NameOf(Employee? e) => e == null ? string.Empty : $"{e.FirstName} {e.LastName}".Trim();
}

/// <summary>An asset with every hand-over, newest first.</summary>
public record AssetDetailDto(AssetDto Asset, IReadOnlyList<AssetAssignmentDto> History)
{
    /// <summary>Maps an asset loaded with all its hand-overs.</summary>
    public static AssetDetailDto From(Asset a) => new(AssetDto.From(a),
        a.Assignments.OrderByDescending(x => x.AssignedDate).ThenByDescending(x => x.Id).Select(AssetAssignmentDto.From).ToList());
}

/// <summary>How many assets are in each status.</summary>
public record AssetCountsDto(int Available, int Assigned, int InRepair, int Retired);

/// <summary>A page of assets with the company's counts by status.</summary>
public record AssetPageDto(IReadOnlyList<AssetDto> Items, int TotalCount, int PageNumber, int PageSize, AssetCountsDto Counts);

/// <summary>An asset the signed-in employee has or had.</summary>
public record MyAssetDto(int AssignmentId, int AssetId, string Name, string AssetTag, string? SerialNumber, string Category,
    DateOnly AssignedDate, DateOnly? ReturnedDate, string? Notes, string? ReturnCondition)
{
    /// <summary>Maps a hand-over loaded with its asset.</summary>
    public static MyAssetDto From(AssetAssignment x) => new(x.Id, x.AssetId, x.Asset.Name, x.Asset.AssetTag, x.Asset.SerialNumber,
        x.Asset.Category, x.AssignedDate, x.ReturnedDate, x.Notes, x.ReturnCondition);
}
