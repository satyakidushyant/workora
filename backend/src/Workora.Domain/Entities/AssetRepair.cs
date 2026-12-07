using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>One trip of an asset to repair or maintenance.</summary>
public class AssetRepair : TenantEntity
{
    /// <summary>The asset.</summary>
    public int AssetId { get; private set; }

    /// <summary>The asset.</summary>
    public Asset Asset { get; private set; } = null!;

    /// <summary>Day it went for repair.</summary>
    public DateOnly SentDate { get; private set; }

    /// <summary>What was wrong with it.</summary>
    public string Issue { get; private set; } = null!;

    /// <summary>Who repairs it (vendor, service centre, in-house team).</summary>
    public string? Vendor { get; private set; }

    /// <summary>Day it came back (or was written off); null while in repair.</summary>
    public DateOnly? ReturnedDate { get; private set; }

    /// <summary>What the repair cost.</summary>
    public decimal? Cost { get; private set; }

    /// <summary>How it ended; null while in repair.</summary>
    public AssetRepairOutcome? Outcome { get; private set; }

    /// <summary>Note made when it came back.</summary>
    public string? ReturnNotes { get; private set; }

    /// <summary>User who sent it.</summary>
    public int? SentByUserId { get; private set; }

    /// <summary>User who closed it.</summary>
    public int? ClosedByUserId { get; private set; }

    private AssetRepair() { }

    /// <summary>Whether it is still in repair.</summary>
    public bool IsOpen => ReturnedDate == null;

    internal static AssetRepair Open(int assetId, DateOnly sentDate, string issue, string? vendor, int? userId) => new()
    {
        AssetId = assetId,
        SentDate = sentDate,
        Issue = issue.Trim(),
        Vendor = Clean(vendor),
        SentByUserId = userId,
        IsActive = true
    };

    internal void Close(DateOnly returnedDate, AssetRepairOutcome outcome, string? vendor, decimal? cost, string? notes, int? userId)
    {
        ReturnedDate = returnedDate;
        Outcome = outcome;
        Vendor = Clean(vendor) ?? Vendor;
        Cost = cost;
        ReturnNotes = Clean(notes);
        ClosedByUserId = userId;
        IsActive = false;
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
