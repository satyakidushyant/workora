using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>A piece of company equipment (laptop, phone, vehicle...) that can be handed to an employee.</summary>
public class Asset : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company that owns the asset.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Display name, e.g. "MacBook Pro 14".</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Tag printed on the asset; unique within the company, stored upper case.</summary>
    public string AssetTag { get; private set; } = null!;

    /// <summary>Manufacturer serial number.</summary>
    public string? SerialNumber { get; private set; }

    /// <summary>Free-text category, e.g. "Laptop", "Phone", "Vehicle".</summary>
    public string Category { get; private set; } = null!;

    /// <summary>Where the asset is.</summary>
    public AssetStatus Status { get; private set; } = AssetStatus.Available;

    /// <summary>What it cost.</summary>
    public decimal? PurchaseCost { get; private set; }

    /// <summary>When it was bought.</summary>
    public DateOnly? PurchaseDate { get; private set; }

    /// <summary>Anything else worth knowing (warranty, configuration...).</summary>
    public string? Notes { get; private set; }

    private readonly List<AssetAssignment> _assignments = new();

    /// <summary>Every hand-over of the asset, current one included.</summary>
    public IReadOnlyCollection<AssetAssignment> Assignments => _assignments.AsReadOnly();

    private readonly List<AssetRepair> _repairs = new();

    /// <summary>Every trip to repair, open or closed.</summary>
    public IReadOnlyCollection<AssetRepair> Repairs => _repairs.AsReadOnly();

    /// <summary>The repair it is in now, if any.</summary>
    public AssetRepair? CurrentRepair => _repairs.FirstOrDefault(r => r.IsOpen);

    /// <summary>Day it last came back from repair.</summary>
    public DateOnly? LastRepairReturnedDate => _repairs.Where(r => r.ReturnedDate != null).Max(r => r.ReturnedDate);

    /// <summary>What all its repairs have cost.</summary>
    public decimal RepairCost => _repairs.Sum(r => r.Cost ?? 0m);

    private Asset() { }

    /// <summary>Registers an available asset.</summary>
    public static Asset Create(int companyId, string name, string assetTag, string category, string? serialNumber,
        decimal? purchaseCost, DateOnly? purchaseDate, string? notes)
    {
        var asset = new Asset { CompanyId = companyId, Status = AssetStatus.Available, IsActive = true };
        asset.Update(name, assetTag, category, serialNumber, purchaseCost, purchaseDate, notes);
        return asset;
    }

    /// <summary>Changes the details (not the status).</summary>
    public void Update(string name, string assetTag, string category, string? serialNumber,
        decimal? purchaseCost, DateOnly? purchaseDate, string? notes)
    {
        Name = name.Trim();
        AssetTag = NormalizeTag(assetTag);
        Category = category.Trim();
        SerialNumber = string.IsNullOrWhiteSpace(serialNumber) ? null : serialNumber.Trim();
        PurchaseCost = purchaseCost;
        PurchaseDate = purchaseDate;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    /// <summary>Tags are compared upper case and trimmed.</summary>
    public static string NormalizeTag(string tag) => tag.Trim().ToUpperInvariant();

    /// <summary>The open hand-over, if the asset is with someone.</summary>
    public AssetAssignment? CurrentAssignment => _assignments.FirstOrDefault(a => a.ReturnedDate == null);

    /// <summary>The day the asset last came back, if ever.</summary>
    public DateOnly? LastReturnedDate => _assignments.Where(a => a.ReturnedDate != null).Max(a => a.ReturnedDate);

    /// <summary>Hands the asset to an employee. Only an available asset can be handed over.</summary>
    public AssetAssignment AssignTo(int employeeId, DateOnly assignedDate, string? notes, int? userId)
    {
        if (Status != AssetStatus.Available)
            throw new DomainException(AssetMessages.OnlyAvailableAssetCanBeAssigned);
        var assignment = AssetAssignment.Create(Id, employeeId, assignedDate, notes, userId);
        _assignments.Add(assignment);
        Status = AssetStatus.Assigned;
        return assignment;
    }

    /// <summary>Takes the asset back; it goes to repair when it needs it, otherwise it is available again.</summary>
    public void TakeBack(DateOnly returnedDate, string? condition, bool needsRepair, int? userId)
    {
        var current = CurrentAssignment;
        if (Status != AssetStatus.Assigned || current == null)
            throw new DomainException(AssetMessages.AssetIsNotWithAnyone);
        if (needsRepair && string.IsNullOrWhiteSpace(condition))
            throw new DomainException(AssetMessages.SayWhatNeedsRepairing);
        current.MarkReturned(returnedDate, condition, userId);
        if (needsRepair)
            _repairs.Add(AssetRepair.Open(Id, returnedDate, condition!, null, userId));
        Status = needsRepair ? AssetStatus.InRepair : AssetStatus.Available;
    }

    /// <summary>Sends an available asset for repair.</summary>
    public AssetRepair SendToRepair(DateOnly sentDate, string issue, string? vendor, int? userId)
    {
        if (Status != AssetStatus.Available)
            throw new DomainException(AssetMessages.OnlyAvailableAssetCanBeSent);
        if (string.IsNullOrWhiteSpace(issue))
            throw new DomainException(AssetMessages.SayWhatIsWrong);
        var repair = AssetRepair.Open(Id, sentDate, issue, vendor, userId);
        _repairs.Add(repair);
        Status = AssetStatus.InRepair;
        return repair;
    }

    /// <summary>The asset is back from repair and available.</summary>
    public void BackFromRepair(DateOnly returnedDate, string? vendor, decimal? cost, string? notes, int? userId)
    {
        if (Status != AssetStatus.InRepair)
            throw new DomainException(AssetMessages.AssetIsNotInRepair);
        CurrentRepair?.Close(returnedDate, AssetRepairOutcome.Fixed, vendor, cost, notes, userId);
        Status = AssetStatus.Available;
    }

    /// <summary>Takes the asset out of use for good. It must not be with anyone.</summary>
    public void Retire(DateOnly today, int? userId)
    {
        if (Status is AssetStatus.Assigned)
            throw new DomainException(AssetMessages.TakeAssetBackBeforeRetiringIt);
        if (Status is AssetStatus.Retired)
            throw new DomainException(AssetMessages.AssetIsAlreadyRetired);
        CurrentRepair?.Close(today, AssetRepairOutcome.WrittenOff, null, null, null, userId);
        Status = AssetStatus.Retired;
    }
}
