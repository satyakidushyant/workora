namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for helpdesk.</summary>
public static class HelpdeskMessages
{
    public const string TicketRaised = "Ticket raised.";
    public const string TicketUpdated = "Ticket updated.";
    public const string TicketAssigned = "Ticket assigned.";
    public const string StatusUpdated = "Ticket updated.";
    public const string ReplyAdded = "Reply added.";
    public const string NoteAdded = "Internal note added.";
    public const string TicketNotFound = "Ticket not found.";
    public const string ActionNotAllowed = "You cannot do that with this ticket.";
    public const string OnlyEmployeesCanRaise = "Only employees can raise tickets. Link your user to an employee first.";
    public const string SubjectIsRequired = "Enter a subject.";
    public const string SubjectTooLong = "The subject can be at most 200 characters.";
    public const string DescriptionIsRequired = "Describe the problem.";
    public const string DescriptionTooLong = "The description can be at most 2000 characters.";
    public const string ChooseCategory = "Choose a category.";
    public const string ChoosePriority = "Choose a priority.";
    public const string TextIsRequired = "Write something.";
    public const string TextTooLong = "The text can be at most 2000 characters.";
    public const string ResolutionIsRequired = "Say how the problem was solved.";
    public const string ReopenReasonIsRequired = "Say what is still wrong.";
    public const string ChooseAgentOfThisCompany = "Choose an employee of this company.";
    public const string AgentHasLeft = "That employee has left.";
    public const string CannotAssignToRaiser = "The person who raised the ticket cannot handle it.";
    public const string AlreadyAssignedToThem = "The ticket is already with them.";
    public const string TicketIsClosed = "The ticket is closed.";
    public const string TicketIsNotFormat = "The ticket is not {0}.";
    public const string OnlyResolvedCanBeReopened = "Only a resolved ticket can be reopened.";
    public const string OnlyAssignedTicketCanBeResolved = "Assign the ticket before resolving it.";

    // Activity lines on a ticket's thread.
    public const string RaisedTicket = "Raised the ticket.";
    public const string TookTicket = "Took the ticket.";
    public const string AssignedToFormat = "Assigned it to {0}.";
    public const string StartedWork = "Started work on it.";
    public const string ResolvedIt = "Resolved it.";
    public const string ReopenedIt = "Reopened it.";
    public const string ClosedIt = "Closed it.";
    public const string WithdrewIt = "Withdrew it.";
    public const string ChangedCategoryFormat = "Set the category to {0}.";
    public const string ChangedPriorityFormat = "Set the priority to {0}.";
}
