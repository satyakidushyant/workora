namespace Workora.Application.Features.Helpdesk.DTOs;

/// <summary>A page of the ticket queue with counts.</summary>
public record TicketPageDto(IReadOnlyList<TicketDto> Items, int TotalCount, int PageNumber, int PageSize, TicketCountsDto Counts);
