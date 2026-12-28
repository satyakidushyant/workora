namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>Body of an assignment: the agent, or empty to take it yourself.</summary>
public record AssignTicketRequest(Guid? AssigneeId);
