using Workora.Domain.Common;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// One numbered version of a policy: its text and/or an attached file. A draft until published; published versions never change.
/// </summary>
public class PolicyVersion : TenantEntity, ICompanyScoped
{
    /// <summary>The company it belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The policy.</summary>
    public int PolicyId { get; private set; }

    /// <summary>The policy.</summary>
    public Policy Policy { get; private set; } = null!;

    /// <summary>1, 2, 3…</summary>
    public int Number { get; private set; }

    /// <summary>Published; otherwise the draft.</summary>
    public bool IsPublished { get; private set; }

    /// <summary>The policy text.</summary>
    public string? Content { get; private set; }

    /// <summary>Storage key of the attached file.</summary>
    public string? FileKey { get; private set; }

    /// <summary>Original name of the attached file.</summary>
    public string? FileName { get; private set; }

    /// <summary>Content type the file is served with.</summary>
    public string? ContentType { get; private set; }

    /// <summary>Size of the attached file.</summary>
    public long? FileSizeBytes { get; private set; }

    /// <summary>What changed since the previous version.</summary>
    public string? ChangeNote { get; private set; }

    /// <summary>When it takes effect.</summary>
    public DateOnly EffectiveDate { get; private set; }

    /// <summary>Who published it.</summary>
    public string? PublishedByName { get; private set; }

    /// <summary>When it was published.</summary>
    public DateTimeOffset? PublishedAt { get; private set; }

    /// <summary>Parameterless constructor for EF Core.</summary>
    private PolicyVersion() { }

    /// <summary>A file is attached.</summary>
    public bool HasFile => FileKey != null;

    internal static PolicyVersion NewDraft(int companyId, int number, string? content, string? changeNote, DateOnly effectiveDate)
    {
        var version = new PolicyVersion { CompanyId = companyId, Number = number, IsActive = true };
        version.Edit(content, changeNote, effectiveDate);
        return version;
    }

    internal static PolicyVersion CopyOf(PolicyVersion current, int number, DateOnly effectiveDate)
    {
        var version = NewDraft(current.CompanyId, number, current.Content, null, effectiveDate);
        if (current.FileKey != null) version.SetFile(current.FileKey, current.FileName!, current.ContentType!, current.FileSizeBytes ?? 0);
        return version;
    }

    internal void Edit(string? content, string? changeNote, DateOnly effectiveDate)
    {
        EnsureDraft();
        var text = string.IsNullOrWhiteSpace(content) ? null : content.Trim();
        var note = string.IsNullOrWhiteSpace(changeNote) ? null : changeNote.Trim();
        if (text?.Length > PolicyLimits.ContentMax || note?.Length > PolicyLimits.ChangeNoteMax) throw new DomainException(PolicyMessages.TextTooLong);
        Content = text;
        ChangeNote = note;
        EffectiveDate = effectiveDate;
    }

    internal void SetFile(string fileKey, string fileName, string contentType, long fileSizeBytes)
    {
        EnsureDraft();
        FileKey = fileKey;
        FileName = fileName;
        ContentType = contentType;
        FileSizeBytes = fileSizeBytes;
    }

    internal void ClearFile()
    {
        EnsureDraft();
        FileKey = null;
        FileName = null;
        ContentType = null;
        FileSizeBytes = null;
    }

    internal void Publish(string publishedByName, DateTimeOffset at)
    {
        EnsureDraft();
        if (Content == null && FileKey == null) throw new DomainException(PolicyMessages.ContentOrFileRequired);
        IsPublished = true;
        PublishedByName = publishedByName;
        PublishedAt = at.ToUniversalTime();
    }

    private void EnsureDraft()
    {
        // Published versions are the record of what employees acknowledged; they never change.
        if (IsPublished) throw new DomainException(PolicyMessages.NoDraft);
    }
}
