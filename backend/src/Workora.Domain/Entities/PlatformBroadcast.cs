using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A notice Workora staff sent to the TenantAdmins of all or some organizations (FR-37.5): platform data, kept as a record of what was sent,
/// to whom and by whom. Each admin got an in-app notification and, when chosen, an email.
/// </summary>
public class PlatformBroadcast : BaseEntity
{
    /// <summary>Gets the title, also the email subject.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>Gets the message.</summary>
    public string Message { get; private set; } = null!;

    /// <summary>Gets what the notice is about.</summary>
    public BroadcastKind Kind { get; private set; }

    /// <summary>Gets whether it went to every organization.</summary>
    public bool AllOrganizations { get; private set; }

    /// <summary>Gets the organizations it went to (tenant ids): the chosen ones, or every one that had admins when sent to all.</summary>
    public int[] TenantIds { get; private set; } = Array.Empty<int>();

    /// <summary>Gets whether it was also emailed.</summary>
    public bool SendEmail { get; private set; }

    /// <summary>Gets how many admins were notified.</summary>
    public int RecipientCount { get; private set; }

    /// <summary>Gets how many emails were queued.</summary>
    public int EmailCount { get; private set; }

    /// <summary>Gets when it was sent.</summary>
    public DateTimeOffset SentAt { get; private set; }

    /// <summary>Gets the platform user who sent it.</summary>
    public int? SentByUserId { get; private set; }

    /// <summary>Gets the sender's name as it was then.</summary>
    public string SentByName { get; private set; } = string.Empty;

    private PlatformBroadcast() { }

    /// <summary>
    /// Records a broadcast sent to the admins of <paramref name="tenantIds"/>.
    /// </summary>
    public static PlatformBroadcast Send(string title, string message, BroadcastKind kind, bool allOrganizations, IEnumerable<int> tenantIds,
        bool sendEmail, int recipients, int emails, int? sentByUserId, string sentByName, DateTimeOffset sentAt)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(BroadcastMessages.TitleRequired);
        if (title.Trim().Length > BroadcastLimits.TitleMaxLength) throw new DomainException(BroadcastMessages.TitleTooLong);
        if (string.IsNullOrWhiteSpace(message)) throw new DomainException(BroadcastMessages.MessageRequired);
        if (message.Trim().Length > BroadcastLimits.MessageMaxLength) throw new DomainException(BroadcastMessages.MessageTooLong);
        if (!Enum.IsDefined(kind)) throw new DomainException(BroadcastMessages.KindInvalid);
        var ids = tenantIds.Distinct().OrderBy(i => i).ToArray();
        if (ids.Length == 0 || recipients <= 0) throw new DomainException(BroadcastMessages.NoAdmins);

        return new PlatformBroadcast
        {
            Title = title.Trim(),
            Message = message.Trim(),
            Kind = kind,
            AllOrganizations = allOrganizations,
            TenantIds = ids,
            SendEmail = sendEmail,
            RecipientCount = recipients,
            EmailCount = sendEmail ? emails : 0,
            SentByUserId = sentByUserId,
            SentByName = sentByName.Trim(),
            SentAt = sentAt,
        };
    }
}

