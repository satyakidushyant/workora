using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Assets.Commands;

/// <summary>Details of an asset, as entered.</summary>
public abstract record AssetFields
{
    /// <summary>Display name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Tag printed on the asset.</summary>
    public string AssetTag { get; init; } = string.Empty;

    /// <summary>Category.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Serial number.</summary>
    public string? SerialNumber { get; init; }

    /// <summary>What it cost.</summary>
    public decimal? PurchaseCost { get; init; }

    /// <summary>When it was bought.</summary>
    public DateOnly? PurchaseDate { get; init; }

    /// <summary>Notes.</summary>
    public string? Notes { get; init; }
}
