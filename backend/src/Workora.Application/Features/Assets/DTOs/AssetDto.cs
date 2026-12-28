using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Assets.DTOs;

/// <summary>An asset in the list.</summary>
public record AssetDto(
    Guid Id,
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
        return new AssetDto(a.Uuid, a.Name, a.AssetTag, a.SerialNumber, a.Category, a.Status, a.PurchaseCost, a.PurchaseDate, a.Notes,
            current == null ? null : new AssetHolderDto(current.Employee?.Uuid ?? Guid.Empty, current.Employee?.EmployeeCode ?? string.Empty,
                AssetAssignmentDto.NameOf(current.Employee), current.AssignedDate),
            a.CreatedAt);
    }
}
