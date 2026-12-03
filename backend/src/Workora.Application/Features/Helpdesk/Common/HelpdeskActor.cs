using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Helpdesk.Common;

/// <summary>The signed-in user as far as the helpdesk goes.</summary>
/// <param name="EmployeeId">Their employee record, if any.</param>
/// <param name="UserId">Their numeric user id.</param>
/// <param name="Name">Their name, for the thread.</param>
/// <param name="IsAgent">Holds helpdesk.manage: works the company's queue.</param>
public record HelpdeskActor(int? EmployeeId, int UserId, string Name, bool IsAgent)
{
    /// <summary>Raised the ticket.</summary>
    public bool IsRaiser(HelpdeskTicket t) => EmployeeId.HasValue && t.RaisedByEmployeeId == EmployeeId;

    /// <summary>The ticket is with them.</summary>
    public bool IsAssignee(HelpdeskTicket t) => EmployeeId.HasValue && t.AssignedToEmployeeId == EmployeeId;

    /// <summary>Handles the ticket: an agent or the person it is assigned to, but never on their own ticket.</summary>
    public bool Handles(HelpdeskTicket t) => (IsAgent || IsAssignee(t)) && !IsRaiser(t);

    /// <summary>May see the ticket.</summary>
    public bool CanSee(HelpdeskTicket t) => IsRaiser(t) || IsAgent || IsAssignee(t);

    /// <summary>May see internal notes.</summary>
    public bool SeesNotes(HelpdeskTicket t) => Handles(t);

    /// <summary>Allowed moves for this user on this ticket.</summary>
    public TicketActionsDto Actions(HelpdeskTicket t)
    {
        var handles = Handles(t);
        var raiser = IsRaiser(t);
        return new TicketActionsDto(
            Assign: IsAgent && !raiser && t.IsOpen,
            Take: IsAgent && !raiser && t.IsOpen && EmployeeId.HasValue && !IsAssignee(t),
            Start: IsAssignee(t) && !raiser && t.Status == TicketStatus.Assigned,
            Resolve: handles && t.IsOpen && t.AssignedToEmployeeId.HasValue,
            Reopen: raiser && t.Status == TicketStatus.Resolved,
            Close: (raiser && t.Status != TicketStatus.Closed) || (handles && t.Status == TicketStatus.Resolved),
            Triage: handles && t.IsOpen,
            Reply: CanSee(t) && t.Status != TicketStatus.Closed,
            Note: handles && t.Status != TicketStatus.Closed);
    }
}
