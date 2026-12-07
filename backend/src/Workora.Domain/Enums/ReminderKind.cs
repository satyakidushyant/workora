namespace Workora.Domain.Enums;

/// <summary>What a sent reminder was about (<c>sent_reminders.kind</c>).</summary>
public enum ReminderKind
{
    /// <summary>An employee's working day without a check-out, or with no attendance at all; the subject is the employee.</summary>
    MissedPunch = 1,

    /// <summary>A document expiring within 30 days, within 7 days, or expired; the subject is the document.</summary>
    DocumentExpiry = 2,

    /// <summary>HR's summary of the company's expiring and expired documents; one a day at most, the subject is 0.</summary>
    DocumentExpirySummary = 3
}
