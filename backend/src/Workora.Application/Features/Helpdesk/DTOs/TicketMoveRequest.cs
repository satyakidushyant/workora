namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>Body of a move: resolution notes, a reopen reason, or an optional closing comment.</summary>
public record TicketMoveRequest(string? Comment);
