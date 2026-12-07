using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository implementation for overtime requests.
/// </summary>
public class OvertimeRequestRepository : GenericRepository<OvertimeRequest>, IOvertimeRequestRepository
{
    private static readonly OvertimeRequestStatus[] Open =
        { OvertimeRequestStatus.PendingManagerApproval, OvertimeRequestStatus.PendingHrApproval, OvertimeRequestStatus.Approved };

    /// <summary>
    /// Initializes a new instance of the <see cref="OvertimeRequestRepository"/> class.
    /// </summary>
    public OvertimeRequestRepository(AppDbContext dbContext) : base(dbContext) { }

    /// <inheritdoc />
    public async Task<OvertimeRequest?> GetWithEmployeeAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.OvertimeRequests.Include(o => o.Employee).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> HasOpenRequestOnAsync(int employeeId, DateOnly date, CancellationToken cancellationToken = default) =>
        await _dbContext.OvertimeRequests.AnyAsync(o => o.EmployeeId == employeeId && o.OvertimeDate == date && Open.Contains(o.Status), cancellationToken);

    /// <inheritdoc />
    public async Task<List<OvertimeRequest>> GetByEmployeeIdAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.OvertimeRequests
            .AsNoTracking()
            .Include(o => o.Employee)
            .Where(o => o.EmployeeId == employeeId)
            .OrderByDescending(o => o.OvertimeDate)
            .ThenByDescending(o => o.CreatedAt)
            .Take(500)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<OvertimeRequest> Items, int TotalCount, decimal TotalHours)> GetPagedAsync(
        int companyId, OvertimeRequestStatus? status, DateOnly? from, DateOnly? to, int? managerEmployeeId, string? searchTerm,
        int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.OvertimeRequests.AsNoTracking().Include(o => o.Employee).Where(o => o.CompanyId == companyId);
        if (status == OvertimeRequestStatus.PendingManagerApproval || status == OvertimeRequestStatus.PendingHrApproval)
        {
            query = query.Where(o => o.Status == OvertimeRequestStatus.PendingManagerApproval || o.Status == OvertimeRequestStatus.PendingHrApproval);
        }
        else if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(o => o.OvertimeDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(o => o.OvertimeDate <= to.Value);
        }

        if (managerEmployeeId.HasValue)
        {
            query = query.Where(o => o.Employee.ManagerId == managerEmployeeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = $"%{searchTerm.Trim()}%";
            query = query.Where(o => EF.Functions.ILike(o.Employee.FirstName, term) || EF.Functions.ILike(o.Employee.LastName, term)
                || EF.Functions.ILike(o.Employee.EmployeeCode, term));
        }

        var total = await query.CountAsync(cancellationToken);
        // Rejected and cancelled hours are only counted when asked for by status.
        var counted = status.HasValue ? query
            : query.Where(o => o.Status != OvertimeRequestStatus.Rejected && o.Status != OvertimeRequestStatus.Cancelled);
        var hours = total == 0 ? 0m : await counted.SumAsync(o => o.HoursRequested, cancellationToken);
        var items = await query
            .OrderByDescending(o => o.OvertimeDate)
            .ThenByDescending(o => o.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total, hours);
    }

    /// <inheritdoc />
    public async Task<List<OvertimeRequest>> GetPayableAsync(int companyId, DateOnly upTo, CancellationToken cancellationToken = default) =>
        await _dbContext.OvertimeRequests
            .Where(o => o.CompanyId == companyId && o.Status == OvertimeRequestStatus.Approved && o.PayrollRunId == null && o.OvertimeDate <= upTo)
            .OrderBy(o => o.OvertimeDate)
            .ThenBy(o => o.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<OvertimeRequest>> GetPaidByRunAsync(int payrollRunId, CancellationToken cancellationToken = default) =>
        await _dbContext.OvertimeRequests.Where(o => o.PayrollRunId == payrollRunId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<List<OvertimeRequest>> GetApprovedBetweenAsync(int companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await _dbContext.OvertimeRequests.AsNoTracking()
            .Include(o => o.Employee).ThenInclude(e => e.Department)
            .Where(o => o.CompanyId == companyId && o.Status == OvertimeRequestStatus.Approved && o.OvertimeDate >= from && o.OvertimeDate <= to)
            .OrderBy(o => o.OvertimeDate).ThenBy(o => o.StartTime)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<int> CountPendingBetweenAsync(int companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await _dbContext.OvertimeRequests.CountAsync(o => o.CompanyId == companyId && o.OvertimeDate >= from && o.OvertimeDate <= to
            && (o.Status == OvertimeRequestStatus.PendingManagerApproval || o.Status == OvertimeRequestStatus.PendingHrApproval), cancellationToken);

    /// <inheritdoc />
    public async Task<Dictionary<int, (int Month, int Year)>> GetRunPeriodsAsync(IReadOnlyCollection<int> payrollRunIds, CancellationToken cancellationToken = default)
    {
        if (payrollRunIds.Count == 0)
        {
            return new Dictionary<int, (int Month, int Year)>();
        }

        var runs = await _dbContext.PayrollRuns.AsNoTracking().Where(r => payrollRunIds.Contains(r.Id))
            .Select(r => new { r.Id, r.PeriodMonth, r.PeriodYear }).ToListAsync(cancellationToken);
        return runs.ToDictionary(r => r.Id, r => (r.PeriodMonth, r.PeriodYear));
    }
}
