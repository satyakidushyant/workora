namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>What the signed-in user may do with a ticket now.</summary>
/// <param name="Assign">Give it to an agent.</param>
/// <param name="Take">Take it themselves.</param>
/// <param name="Start">Start work (the assignee).</param>
/// <param name="Resolve">Say how it was solved.</param>
/// <param name="Reopen">Send a resolved ticket back (the employee).</param>
/// <param name="Close">Confirm a resolution, or withdraw an open ticket.</param>
/// <param name="Triage">Change category and priority.</param>
/// <param name="Reply">Write to everyone on the ticket.</param>
/// <param name="Note">Write an internal note for agents.</param>
public record TicketActionsDto(bool Assign, bool Take, bool Start, bool Resolve, bool Reopen, bool Close, bool Triage, bool Reply, bool Note);
