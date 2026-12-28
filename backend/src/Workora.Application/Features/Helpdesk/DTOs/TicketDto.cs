using Workora.Application.Features.Helpdesk.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>A ticket in a list.</summary>
public record TicketDto(
    Guid Id,
    string TicketNumber,
    string Subject,
    string Description,
    TicketCategory Category,
    TicketPriority Priority,
    TicketStatus Status,
    Guid RaisedById,
    string RaisedByCode,
    string RaisedByName,
    Guid? AssigneeId,
    string? AssigneeName,
    string? ResolutionNotes,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset? ClosedAt,
    TicketActionsDto Actions)
{
    private static string NameOf(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    /// <summary>Maps a ticket loaded with its people.</summary>
    public static TicketDto From(HelpdeskTicket t, HelpdeskActor actor) => new(
        t.Uuid, t.TicketNumber, t.Subject, t.Description, t.Category, t.Priority, t.Status,
        t.RaisedByEmployee?.Uuid ?? Guid.Empty, t.RaisedByEmployee?.EmployeeCode ?? string.Empty, t.RaisedByEmployee != null ? NameOf(t.RaisedByEmployee) : string.Empty,
        t.AssignedToEmployee?.Uuid, t.AssignedToEmployee != null ? NameOf(t.AssignedToEmployee) : null,
        t.ResolutionNotes, t.CreatedAt, t.ResolvedAt, t.ClosedAt, actor.Actions(t));
}
