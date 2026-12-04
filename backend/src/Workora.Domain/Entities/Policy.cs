using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A company policy (handbook, code of conduct, leave policy…) with numbered versions (FR-35.1).
/// It starts as a draft only HR sees; publishing makes its draft version the current one. A published policy gets a new
/// version by drafting and publishing it again; employees acknowledge the current version (FR-35.2).
/// </summary>
public class Policy : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The company it belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Title, e.g. "Leave policy".</summary>
    public string Title { get; private set; } = null!;

    /// <summary>What it is about.</summary>
    public PolicyCategory Category { get; private set; } = PolicyCategory.Other;

    /// <summary>A short summary shown in lists.</summary>
    public string? Summary { get; private set; }

    /// <summary>Employees are asked to acknowledge each published version.</summary>
    public bool RequiresAcknowledgment { get; private set; }

    /// <summary>Where it stands.</summary>
    public PolicyStatus Status { get; private set; } = PolicyStatus.Draft;

    /// <summary>Number of the published version in force; 0 before the first publication.</summary>
    public int CurrentVersionNumber { get; private set; }

    private readonly List<PolicyVersion> _versions = new();

    /// <summary>Its versions: the published ones and at most one draft.</summary>
    public IReadOnlyCollection<PolicyVersion> Versions => _versions.AsReadOnly();

    /// <summary>Parameterless constructor for EF Core.</summary>
    private Policy() { }

    /// <summary>The version in force, or null before the first publication.</summary>
    public PolicyVersion? Current => CurrentVersionNumber == 0 ? null : _versions.FirstOrDefault(v => v.Number == CurrentVersionNumber);

    /// <summary>The version being drafted, if any.</summary>
    public PolicyVersion? Draft => _versions.FirstOrDefault(v => !v.IsPublished);

    /// <summary>Creates a draft policy with its first, draft version.</summary>
    public static Policy Create(int companyId, string title, PolicyCategory category, string? summary, bool requiresAcknowledgment,
        string? content, DateOnly effectiveDate)
    {
        var policy = new Policy { CompanyId = companyId, Status = PolicyStatus.Draft, IsActive = true };
        policy.SetDetails(title, category, summary, requiresAcknowledgment);
        policy._versions.Add(PolicyVersion.NewDraft(companyId, 1, content, null, effectiveDate));
        return policy;
    }

    /// <summary>Changes the title, category, summary and whether acknowledgment is asked.</summary>
    public void Update(string title, PolicyCategory category, string? summary, bool requiresAcknowledgment)
    {
        EnsureNotArchived();
        SetDetails(title, category, summary, requiresAcknowledgment);
    }

    /// <summary>Changes the draft version's text, note on what changed and effective date.</summary>
    public void SaveDraft(string? content, string? changeNote, DateOnly effectiveDate)
    {
        EnsureNotArchived();
        RequireDraft().Edit(content, changeNote, effectiveDate);
    }

    /// <summary>Starts the next version as a draft, copied from the current one.</summary>
    public void StartNewVersion(DateOnly effectiveDate)
    {
        if (Status != PolicyStatus.Published) throw new DomainException(PolicyMessages.NotPublished);
        if (Draft != null) throw new DomainException(PolicyMessages.DraftExists);
        _versions.Add(PolicyVersion.CopyOf(Current!, _versions.Max(v => v.Number) + 1, effectiveDate));
    }

    /// <summary>Attaches a file to the draft version (in place of any earlier one).</summary>
    public void AttachDraftFile(string fileKey, string fileName, string contentType, long fileSizeBytes)
    {
        EnsureNotArchived();
        RequireDraft().SetFile(fileKey, fileName, contentType, fileSizeBytes);
    }

    /// <summary>Removes the draft version's file.</summary>
    public void RemoveDraftFile()
    {
        EnsureNotArchived();
        RequireDraft().ClearFile();
    }

    /// <summary>Throws away the draft of a new version. The first version cannot be discarded; the policy is deleted instead.</summary>
    public void DiscardDraft()
    {
        var draft = RequireDraft();
        if (CurrentVersionNumber == 0) throw new DomainException(PolicyMessages.CannotDiscardFirstDraft);
        _versions.Remove(draft);
    }

    /// <summary>Publishes the draft version; it becomes the version in force.</summary>
    public void Publish(string publishedByName, DateTimeOffset at)
    {
        EnsureNotArchived();
        var draft = RequireDraft();
        draft.Publish(publishedByName, at);
        CurrentVersionNumber = draft.Number;
        Status = PolicyStatus.Published;
    }

    /// <summary>Takes the policy out of force; employees no longer see it.</summary>
    public void Archive()
    {
        if (Status != PolicyStatus.Published) throw new DomainException(PolicyMessages.NotPublished);
        Status = PolicyStatus.Archived;
    }

    /// <summary>Puts an archived policy back in force.</summary>
    public void Restore()
    {
        if (Status != PolicyStatus.Archived) throw new DomainException(PolicyMessages.NotArchived);
        Status = PolicyStatus.Published;
    }

    /// <summary>Removes a policy that was never published.</summary>
    public void Delete(DateTimeOffset at)
    {
        if (Status != PolicyStatus.Draft) throw new DomainException(PolicyMessages.OnlyNeverPublishedDeleted);
        IsDeleted = true;
        IsActive = false;
        DeletedAt = at;
    }

    private PolicyVersion RequireDraft() => Draft ?? throw new DomainException(PolicyMessages.NoDraft);

    private void EnsureNotArchived()
    {
        if (Status == PolicyStatus.Archived) throw new DomainException(PolicyMessages.ArchivedCannotChange);
    }

    private void SetDetails(string title, PolicyCategory category, string? summary, bool requiresAcknowledgment)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(PolicyMessages.TitleIsRequired);
        if (title.Trim().Length > PolicyLimits.TitleMax) throw new DomainException(PolicyMessages.TextTooLong);
        if (!Enum.IsDefined(category)) throw new DomainException(PolicyMessages.ChooseCategory);
        var s = string.IsNullOrWhiteSpace(summary) ? null : summary.Trim();
        if (s?.Length > PolicyLimits.SummaryMax) throw new DomainException(PolicyMessages.TextTooLong);
        Title = title.Trim();
        Category = category;
        Summary = s;
        RequiresAcknowledgment = requiresAcknowledgment;
    }
}
