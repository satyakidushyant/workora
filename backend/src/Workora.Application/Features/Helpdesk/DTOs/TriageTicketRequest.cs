using Workora.Domain.Enums;

namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>Body of a category and priority change.</summary>
public record TriageTicketRequest(TicketCategory Category, TicketPriority Priority);
