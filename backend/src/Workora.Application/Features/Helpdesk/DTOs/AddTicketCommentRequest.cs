namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>Body of a reply or internal note.</summary>
public record AddTicketCommentRequest(string Body, bool Internal);
