namespace Workora.Domain.Enums;

/// <summary>A move on a ticket.</summary>
public enum TicketMove
{
    /// <summary>Assigned → in progress (the agent).</summary>
    Start = 1,

    /// <summary>Say how it was solved (the agent).</summary>
    Resolve = 2,

    /// <summary>Resolved → back to the agent (the employee, with a reason).</summary>
    Reopen = 3,

    /// <summary>Confirm a resolution, or withdraw an open ticket.</summary>
    Close = 4
}
