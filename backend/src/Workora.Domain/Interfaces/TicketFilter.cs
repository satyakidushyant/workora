using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>Filters for the ticket queue.</summary>
/// <param name="Status">One status.</param>
/// <param name="OpenOnly">Only tickets someone still has to act on (ignored when Status is set).</param>
/// <param name="UnassignedOnly">Only tickets nobody has taken.</param>
/// <param name="Category">One category.</param>
/// <param name="Priority">One priority.</param>
/// <param name="AssigneeEmployeeId">One agent.</param>
/// <param name="SearchTerm">Number, subject or the employee's name or code.</param>
public record TicketFilter(TicketStatus? Status, bool OpenOnly, bool UnassignedOnly, TicketCategory? Category, TicketPriority? Priority, int? AssigneeEmployeeId, string? SearchTerm);
