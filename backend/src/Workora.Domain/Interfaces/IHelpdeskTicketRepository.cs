using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>Helpdesk tickets and their threads.</summary>
public interface IHelpdeskTicketRepository : IRepository<HelpdeskTicket>
{
    /// <summary>The ticket with its people and thread (tracked).</summary>
    Task<HelpdeskTicket?> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Tickets an employee raised, open first.</summary>
    Task<IReadOnlyList<HelpdeskTicket>> GetRaisedByAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>Tickets given to an employee to handle, open first.</summary>
    Task<IReadOnlyList<HelpdeskTicket>> GetAssignedToAsync(int employeeId, CancellationToken cancellationToken = default);

    /// <summary>A page of a company's tickets.</summary>
    Task<(IReadOnlyList<HelpdeskTicket> Items, int TotalCount)> GetPagedAsync(int companyId, TicketFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Unassigned, open and waiting-on-the-agent counts of a company's tickets.</summary>
    Task<(int Unassigned, int Open, int AssignedToMe)> CountAsync(int companyId, int? agentEmployeeId, CancellationToken cancellationToken = default);

    /// <summary>The next ticket number of a company for a year (TKT-2026-0001).</summary>
    Task<string> NextNumberAsync(int companyId, int year, CancellationToken cancellationToken = default);
}
