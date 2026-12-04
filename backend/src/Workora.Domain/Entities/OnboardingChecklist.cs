using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// One item of a company's onboarding checklist (the template copied into each new joiner's onboarding).
/// Removing an item clears <see cref="BaseEntity.IsActive"/>; onboardings already started keep their copy.
/// </summary>
public class OnboardingChecklist : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The company whose checklist this is.</summary>
    public int CompanyId { get; private set; }

    /// <summary>What needs doing.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>More detail, shown to whoever does it.</summary>
    public string? Description { get; private set; }

    /// <summary>Who does it.</summary>
    public OnboardingOwner Owner { get; private set; }

    /// <summary>Whether onboarding can finish without it (required items cannot be waived).</summary>
    public bool IsMandatory { get; private set; } = true;

    /// <summary>When it is due, in days from the joining date (negative: before joining).</summary>
    public int DueDays { get; private set; }

    /// <summary>The document the joiner hands in, for document items.</summary>
    public OnboardingDocument? DocumentType { get; private set; }

    /// <summary>Position in the checklist.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Parameterless constructor for EF Core.</summary>
    private OnboardingChecklist() { }

    /// <summary>Creates a checklist item.</summary>
    public static OnboardingChecklist Create(int companyId, string title, string? description, OnboardingOwner owner, bool isMandatory,
        int dueDays, OnboardingDocument? documentType, int sortOrder)
    {
        var item = new OnboardingChecklist { CompanyId = companyId, SortOrder = sortOrder, IsActive = true };
        item.Update(title, description, owner, isMandatory, dueDays, documentType);
        return item;
    }

    /// <summary>Changes the item (onboardings already started are not affected).</summary>
    public void Update(string title, string? description, OnboardingOwner owner, bool isMandatory, int dueDays, OnboardingDocument? documentType)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(OnboardingMessages.TitleIsRequired);
        if (dueDays is < OnboardingLimits.DueDaysMin or > OnboardingLimits.DueDaysMax)
            throw new DomainException(string.Format(OnboardingMessages.DueDaysOutOfRangeFormat, OnboardingLimits.DueDaysMin, OnboardingLimits.DueDaysMax));
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Owner = owner;
        IsMandatory = isMandatory;
        DueDays = dueDays;
        DocumentType = documentType;
    }

    /// <summary>Takes the item out of the checklist.</summary>
    public void Remove() => IsActive = false;
}
