using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// One item of an employee's onboarding. Pending → Done (or Waived, optional items only);
/// a document item goes Pending → Submitted (handed in) → Done (checked by HR), or back to Pending when sent back.
/// </summary>
public class OnboardingItem : TenantAuditableEntity
{
    /// <summary>The onboarding this item belongs to.</summary>
    public int OnboardingId { get; private set; }

    /// <summary>The checklist item it was copied from (null for items added to one joiner).</summary>
    public int? ChecklistId { get; private set; }

    /// <summary>What needs doing.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>More detail.</summary>
    public string? Description { get; private set; }

    /// <summary>Who does it.</summary>
    public OnboardingOwner Owner { get; private set; }

    /// <summary>Whether it can be waived (required items cannot).</summary>
    public bool IsMandatory { get; private set; }

    /// <summary>When it is due.</summary>
    public DateOnly DueDate { get; private set; }

    /// <summary>The document handed in, for document items.</summary>
    public OnboardingDocument? DocumentType { get; private set; }

    /// <summary>Position in the onboarding.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Where the item stands.</summary>
    public OnboardingItemStatus Status { get; private set; } = OnboardingItemStatus.Pending;

    /// <summary>Storage key of the handed-in document.</summary>
    public string? FileKey { get; private set; }

    /// <summary>Original file name of the handed-in document.</summary>
    public string? FileName { get; private set; }

    /// <summary>Content type of the handed-in document.</summary>
    public string? ContentType { get; private set; }

    /// <summary>When the document was handed in.</summary>
    public DateTimeOffset? SubmittedAt { get; private set; }

    /// <summary>The latest remark: why it was sent back or waived.</summary>
    public string? Note { get; private set; }

    /// <summary>Who closed it (done or waived).</summary>
    public string? CompletedByName { get; private set; }

    /// <summary>When it was closed.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Parameterless constructor for EF Core.</summary>
    private OnboardingItem() { }

    /// <summary>Creates an item; use <see cref="Onboarding.Start"/> or <see cref="Onboarding.AddItem"/>.</summary>
    internal static OnboardingItem Create(int? checklistId, string title, string? description, OnboardingOwner owner, bool isMandatory,
        DateOnly dueDate, OnboardingDocument? documentType, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(OnboardingMessages.TitleIsRequired);
        return new OnboardingItem
        {
            ChecklistId = checklistId,
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Owner = owner,
            IsMandatory = isMandatory,
            DueDate = dueDate,
            DocumentType = documentType,
            SortOrder = sortOrder,
            IsActive = true
        };
    }

    /// <summary>Done or waived.</summary>
    public bool IsClosed => Status is OnboardingItemStatus.Done or OnboardingItemStatus.Waived;

    /// <summary>Whether a document is attached.</summary>
    public bool HasFile => FileKey != null;

    /// <summary>Open and past its due date.</summary>
    public bool IsOverdue(DateOnly today) => !IsClosed && DueDate < today;

    /// <summary>Hands in (or replaces) the document; an earlier file stays in storage.</summary>
    public void Submit(string fileKey, string fileName, string contentType, DateTimeOffset at)
    {
        if (DocumentType == null) throw new DomainException(OnboardingMessages.ItemIsNotDocument);
        if (IsClosed) throw new DomainException(OnboardingMessages.ItemIsNotOpen);
        FileKey = fileKey;
        FileName = fileName;
        ContentType = contentType;
        SubmittedAt = at.ToUniversalTime();
        Status = OnboardingItemStatus.Submitted;
        Note = null;
    }

    /// <summary>Marks the item done (for a document: accepted).</summary>
    public void Complete(string byName, DateTimeOffset at)
    {
        if (IsClosed) throw new DomainException(OnboardingMessages.ItemIsNotOpen);
        Status = OnboardingItemStatus.Done;
        CompletedByName = byName;
        CompletedAt = at.ToUniversalTime();
        Note = null;
    }

    /// <summary>Returns a handed-in document; the joiner hands in a new one.</summary>
    public void SendBack(string reason)
    {
        if (Status != OnboardingItemStatus.Submitted) throw new DomainException(OnboardingMessages.ItemIsNotSubmitted);
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException(OnboardingMessages.ReasonIsRequired);
        Status = OnboardingItemStatus.Pending;
        Note = reason.Trim();
    }

    /// <summary>Marks an optional item as not needed.</summary>
    public void Waive(string reason, string byName, DateTimeOffset at)
    {
        if (IsMandatory) throw new DomainException(OnboardingMessages.MandatoryCannotBeWaived);
        if (IsClosed) throw new DomainException(OnboardingMessages.ItemIsNotOpen);
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException(OnboardingMessages.ReasonIsRequired);
        Status = OnboardingItemStatus.Waived;
        Note = reason.Trim();
        CompletedByName = byName;
        CompletedAt = at.ToUniversalTime();
    }

    /// <summary>Opens a done or waived item again (a handed-in document goes back to waiting for a check).</summary>
    public void Reopen()
    {
        if (!IsClosed) throw new DomainException(OnboardingMessages.ItemIsNotClosed);
        Status = HasFile ? OnboardingItemStatus.Submitted : OnboardingItemStatus.Pending;
        CompletedByName = null;
        CompletedAt = null;
        Note = null;
    }
}
