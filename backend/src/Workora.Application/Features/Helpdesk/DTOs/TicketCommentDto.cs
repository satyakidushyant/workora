using Workora.Domain.Enums;

namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>A reply, internal note or activity line.</summary>
public record TicketCommentDto(Guid Id, TicketCommentKind Kind, string AuthorName, string Body, DateTimeOffset CreatedAt, bool IsMine);
