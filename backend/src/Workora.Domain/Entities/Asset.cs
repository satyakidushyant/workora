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
        current.MarkReturned(returnedDate, condition, userId);
        Status = needsRepair ? AssetStatus.InRepair : AssetStatus.Available;
    }

    /// <summary>Sends an available asset for repair.</summary>
    public void SendToRepair()
    {
        if (Status != AssetStatus.Available)
            throw new DomainException(AssetMessages.OnlyAvailableAssetCanBeSent);
        Status = AssetStatus.InRepair;
    }

    /// <summary>The asset is back from repair and available.</summary>
    public void BackFromRepair()
    {
        if (Status != AssetStatus.InRepair)
            throw new DomainException(AssetMessages.AssetIsNotInRepair);
        Status = AssetStatus.Available;
    }

    /// <summary>Takes the asset out of use for good. It must not be with anyone.</summary>
    public void Retire()
    {
        if (Status is AssetStatus.Assigned)
            throw new DomainException(AssetMessages.TakeAssetBackBeforeRetiringIt);
        if (Status is AssetStatus.Retired)
            throw new DomainException(AssetMessages.AssetIsAlreadyRetired);
        Status = AssetStatus.Retired;
    }
}
