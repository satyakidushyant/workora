using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IHelpdeskTicketRepository"/>.</summary>
public class HelpdeskTicketRepository : GenericRepository<HelpdeskTicket>, IHelpdeskTicketRepository
{
    /// <summary>Initializes a new instance of the <see cref="HelpdeskTicketRepository"/> class.</summary>
    public HelpdeskTicketRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <summary>Open first (most urgent, oldest), then the rest newest first.</summary>
    private static IQueryable<HelpdeskTicket> OpenFirst(IQueryable<HelpdeskTicket> q) =>
        q.OrderBy(t => t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed)
         .ThenByDescending(t => t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed ? t.Id : 0)
         .ThenByDescending(t => t.Priority).ThenBy(t => t.Id);

    private IQueryable<HelpdeskTicket> WithPeople() => _dbContext.Set<HelpdeskTicket>().AsNoTracking()
        .Include(t => t.RaisedByEmployee)
        .Include(t => t.AssignedToEmployee);

    /// <inheritdoc />
    public async Task<HelpdeskTicket?> GetDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<HelpdeskTicket>()
            .Include(t => t.RaisedByEmployee)
            .Include(t => t.AssignedToEmployee)
            .Include(t => t.Comments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<HelpdeskTicket>> GetRaisedByAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await OpenFirst(WithPeople().Where(t => t.RaisedByEmployeeId == employeeId)).Take(500).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<HelpdeskTicket>> GetAssignedToAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await OpenFirst(WithPeople().Where(t => t.AssignedToEmployeeId == employeeId)).Take(500).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<HelpdeskTicket> Items, int TotalCount)> GetPagedAsync(int companyId, TicketFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<HelpdeskTicket>().AsNoTracking().Where(t => t.CompanyId == companyId);
        if (filter.Status.HasValue)
            q = q.Where(t => t.Status == filter.Status.Value);
        else if (filter.OpenOnly)
            q = q.Where(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.Assigned || t.Status == TicketStatus.InProgress);
        if (filter.UnassignedOnly)
            q = q.Where(t => t.AssignedToEmployeeId == null && t.Status != TicketStatus.Closed);
        if (filter.Category.HasValue)
            q = q.Where(t => t.Category == filter.Category.Value);
        if (filter.Priority.HasValue)
            q = q.Where(t => t.Priority == filter.Priority.Value);
        if (filter.AssigneeEmployeeId.HasValue)
            q = q.Where(t => t.AssignedToEmployeeId == filter.AssigneeEmployeeId.Value);
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            q = q.Where(t => t.TicketNumber.ToLower().Contains(term)
                || t.Subject.ToLower().Contains(term)
                || (t.RaisedByEmployee.FirstName + " " + t.RaisedByEmployee.LastName).ToLower().Contains(term)
                || t.RaisedByEmployee.EmployeeCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await OpenFirst(q.Include(t => t.RaisedByEmployee).Include(t => t.AssignedToEmployee))
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(int Unassigned, int Open, int AssignedToMe)> CountAsync(int companyId, int? agentEmployeeId, CancellationToken cancellationToken = default)
    {
        var open = _dbContext.Set<HelpdeskTicket>().AsNoTracking()
            .Where(t => t.CompanyId == companyId && (t.Status == TicketStatus.Open || t.Status == TicketStatus.Assigned || t.Status == TicketStatus.InProgress));
        var me = agentEmployeeId ?? -1;
        return (await open.CountAsync(t => t.AssignedToEmployeeId == null, cancellationToken),
            await open.CountAsync(cancellationToken),
            await open.CountAsync(t => t.AssignedToEmployeeId == me, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<string> NextNumberAsync(int companyId, int year, CancellationToken cancellationToken = default)
    {
        var prefix = $"TKT-{year}-";
        // Deleted tickets keep their numbers, so look past the soft-delete filter (the company id keeps it to this tenant).
        var last = await _dbContext.Set<HelpdeskTicket>().IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.CompanyId == companyId && t.TicketNumber.StartsWith(prefix))
            .OrderByDescending(t => t.TicketNumber.Length).ThenByDescending(t => t.TicketNumber)
            .Select(t => t.TicketNumber)
            .FirstOrDefaultAsync(cancellationToken);
        var next = last != null && int.TryParse(last[prefix.Length..], out var n) ? n + 1 : 1;
        return $"{prefix}{next:D4}";
    }
}
