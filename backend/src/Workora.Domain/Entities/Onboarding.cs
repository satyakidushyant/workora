using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// The onboarding of one employee: a copy of the company checklist with due dates from the joining date.
/// In progress → Completed when every item is done or waived (back to in progress if one is reopened); or Cancelled.
/// </summary>
public class Onboarding : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The employee's company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The new joiner.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Navigation property to the new joiner.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>The joining date due dates count from.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Where the onboarding stands.</summary>
    public OnboardingStatus Status { get; private set; } = OnboardingStatus.InProgress;

    /// <summary>When the last item was closed.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Why it was cancelled.</summary>
    public string? CancelReason { get; private set; }

    private readonly List<OnboardingItem> _items = new();

    /// <summary>The items, in checklist order.</summary>
    public IReadOnlyCollection<OnboardingItem> Items => _items.AsReadOnly();

    /// <summary>Parameterless constructor for EF Core.</summary>
    private Onboarding() { }

    /// <summary>Starts an onboarding from the company's checklist.</summary>
    public static Onboarding Start(int companyId, int employeeId, DateOnly startDate, IEnumerable<OnboardingChecklist> checklist)
    {
        var onboarding = new Onboarding { CompanyId = companyId, EmployeeId = employeeId, StartDate = startDate, IsActive = true };
        var order = 0;
        foreach (var c in checklist.Where(c => c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Id))
        {
            onboarding._items.Add(OnboardingItem.Create(c.Id, c.Title, c.Description, c.Owner, c.IsMandatory,
                startDate.AddDays(c.DueDays), c.DocumentType, ++order));
        }
        if (onboarding._items.Count == 0) throw new DomainException(OnboardingMessages.ChecklistIsEmpty);
        return onboarding;
    }

    /// <summary>Whether items can still change.</summary>
    public bool IsOpen => Status != OnboardingStatus.Cancelled;

    /// <summary>Items done or waived.</summary>
    public int ClosedCount => _items.Count(i => i.IsClosed);

    /// <summary>Documents waiting for HR.</summary>
    public int ToCheckCount => _items.Count(i => i.Status == OnboardingItemStatus.Submitted);

    /// <summary>Open items past their due date.</summary>
    public int OverdueCount(DateOnly today) => _items.Count(i => i.IsOverdue(today));

    /// <summary>The earliest due date of an open item.</summary>
    public DateOnly? NextDueDate => _items.Where(i => !i.IsClosed).Select(i => (DateOnly?)i.DueDate).Min();

    /// <summary>Adds an item for this joiner only.</summary>
    public OnboardingItem AddItem(string title, string? description, OnboardingOwner owner, bool isMandatory, DateOnly dueDate, OnboardingDocument? documentType, DateTimeOffset at)
    {
        EnsureOpen();
        var item = OnboardingItem.Create(null, title, description, owner, isMandatory, dueDate, documentType, _items.Count == 0 ? 1 : _items.Max(i => i.SortOrder) + 1);
        _items.Add(item);
        Refresh(at);
        return item;
    }

    /// <summary>Stops the onboarding.</summary>
    public void Cancel(string reason)
    {
        if (Status != OnboardingStatus.InProgress) throw new DomainException(OnboardingMessages.OnboardingIsNotInProgress);
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException(OnboardingMessages.ReasonIsRequired);
        Status = OnboardingStatus.Cancelled;
        CancelReason = reason.Trim();
    }

    /// <summary>Throws when the onboarding was cancelled.</summary>
    public void EnsureOpen()
    {
        if (!IsOpen) throw new DomainException(OnboardingMessages.OnboardingIsCancelled);
    }

    /// <summary>Completes the onboarding when nothing is open, or puts it back in progress when something is.</summary>
    public void Refresh(DateTimeOffset at)
    {
        if (!IsOpen) return;
        var allClosed = _items.Count > 0 && _items.All(i => i.IsClosed);
        if (allClosed && Status == OnboardingStatus.InProgress)
        {
            Status = OnboardingStatus.Completed;
            CompletedAt = at.ToUniversalTime();
        }
        else if (!allClosed && Status == OnboardingStatus.Completed)
        {
            Status = OnboardingStatus.InProgress;
            CompletedAt = null;
        }
    }
}
