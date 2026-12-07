using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// A reminder already sent, so the daily run never sends it twice: what it was about (<see cref="Kind"/> and <see cref="SubjectId"/>) and which
/// occasion (<see cref="Key"/>: the day of a missed punch, or a document's stage and expiry date).
/// </summary>
public class SentReminder : TenantEntity, ICompanyScoped
{
    /// <summary>Gets the company the reminder belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets what the reminder was about.</summary>
    public ReminderKind Kind { get; private set; }

    /// <summary>Gets the employee or document reminded about; 0 for a summary.</summary>
    public int SubjectId { get; private set; }

    /// <summary>Gets the occasion, e.g. <c>2026-12-06</c> or <c>week:2027-01-05</c>.</summary>
    public string Key { get; private set; } = null!;

    /// <summary>Gets when it was sent.</summary>
    public DateTimeOffset SentAt { get; private set; }

    private SentReminder() { }

    /// <summary>Records a reminder sent.</summary>
    public static SentReminder Create(int companyId, ReminderKind kind, int subjectId, string key, DateTimeOffset sentAt) => new()
    {
        CompanyId = companyId,
        Kind = kind,
        SubjectId = subjectId,
        Key = key,
        SentAt = sentAt,
        IsActive = true
    };
}
