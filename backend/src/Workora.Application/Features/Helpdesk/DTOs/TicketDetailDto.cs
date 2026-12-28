using Workora.Application.Features.Helpdesk.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>A ticket with its thread, oldest first; internal notes only for those handling it.</summary>
public record TicketDetailDto(TicketDto Ticket, IReadOnlyList<TicketCommentDto> Comments)
{
    /// <summary>Maps a ticket loaded with its thread.</summary>
    public static TicketDetailDto From(HelpdeskTicket t, HelpdeskActor actor)
    {
        var notes = actor.SeesNotes(t);
        return new(TicketDto.From(t, actor),
            t.Comments.Where(c => notes || c.Kind != TicketCommentKind.InternalNote)
                .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
                .Select(c => new TicketCommentDto(c.Uuid, c.Kind, c.AuthorName, c.Body, c.CreatedAt, c.AuthorUserId == actor.UserId && actor.UserId != 0))
                .ToList());
    }
}
