namespace Workora.Domain.Enums;

/// <summary>What a ticket comment is.</summary>
public enum TicketCommentKind
{
    /// <summary>Written to everyone on the ticket.</summary>
    Reply = 1,

    /// <summary>Seen only by helpdesk agents.</summary>
    InternalNote = 2,

    /// <summary>Recorded when the ticket changed (assigned, resolved, reopened).</summary>
    Activity = 3
}
