using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>A reply, an internal note or an activity line on a ticket.</summary>
public class HelpdeskTicketComment : TenantAuditableEntity
{
    /// <summary>The ticket.</summary>
    public int TicketId { get; private set; }

    /// <summary>Reply, internal note or activity.</summary>
    public TicketCommentKind Kind { get; private set; }

    /// <summary>Author's user id.</summary>
    public int? AuthorUserId { get; private set; }

    /// <summary>Author's name at the time.</summary>
    public string AuthorName { get; private set; } = string.Empty;

    /// <summary>Text.</summary>
    public string Body { get; private set; } = string.Empty;

    private HelpdeskTicketComment() { }

    internal static HelpdeskTicketComment Create(int ticketId, TicketCommentKind kind, int? authorUserId, string authorName, string body)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException(HelpdeskMessages.TextIsRequired);
        return new HelpdeskTicketComment
        {
            TicketId = ticketId,
            Kind = kind,
            AuthorUserId = authorUserId,
            AuthorName = authorName.Trim(),
            Body = body.Trim()
        };
    }
}
