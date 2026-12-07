namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of asset repair records.</summary>
public static class AssetRepairLimits
{
    /// <summary>Longest description of what is wrong.</summary>
    public const int IssueMaxLength = 500;

    /// <summary>Longest repairer or vendor name.</summary>
    public const int VendorMaxLength = 150;

    /// <summary>Longest note made when the asset comes back.</summary>
    public const int NotesMaxLength = 500;

    /// <summary>Highest repair cost.</summary>
    public const decimal MaxCost = 100_000_000m;

    /// <summary>Most repairs listed at once in the repair log.</summary>
    public const int MaxListed = 500;
}
