namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>Queue counts: nobody has it, still open, open and with me.</summary>
public record TicketCountsDto(int Unassigned, int Open, int AssignedToMe);
