using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository for policies, their versions and acknowledgments.
/// </summary>
public class PolicyRepository : GenericRepository<Policy>, IPolicyRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PolicyRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public PolicyRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<Employee> CurrentEmployees(int companyId) =>
        _dbContext.Set<Employee>().AsNoTracking()
            .Where(e => e.CompanyId == companyId && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated);

    /// <inheritdoc />
    public async Task<Policy?> GetDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Policy>().Include(p => p.Versions).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Policy> Items, int TotalCount)> GetPagedAsync(int companyId, bool publishedOnly, PolicyStatus? status,
        PolicyCategory? category, string? searchTerm, int? toAcknowledgeBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<Policy>().AsNoTracking().Where(p => p.CompanyId == companyId);
        if (publishedOnly) q = q.Where(p => p.Status == PolicyStatus.Published);
        if (status.HasValue) q = q.Where(p => p.Status == status.Value);
        if (category.HasValue) q = q.Where(p => p.Category == category.Value);
        if (toAcknowledgeBy.HasValue) q = ToAcknowledge(q, toAcknowledgeBy.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(p => p.Title.ToLower().Contains(term) || (p.Summary != null && p.Summary.ToLower().Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q.OrderBy(p => p.Status).ThenBy(p => p.Title).ThenBy(p => p.Id)
            .Include(p => p.Versions)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    private IQueryable<Policy> ToAcknowledge(IQueryable<Policy> q, int employeeId) =>
        q.Where(p => p.Status == PolicyStatus.Published && p.RequiresAcknowledgment
            && !_dbContext.Set<PolicyAcknowledgment>().Any(a => a.PolicyId == p.Id && a.EmployeeId == employeeId && a.PolicyVersion.Number == p.CurrentVersionNumber));

    /// <inheritdoc />
    public async Task<(int Published, int Drafts, int Archived)> CountAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var counts = await _dbContext.Set<Policy>().AsNoTracking().Where(p => p.CompanyId == companyId)
            .GroupBy(p => p.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        int Of(PolicyStatus s) => counts.FirstOrDefault(c => c.Key == s)?.Count ?? 0;
        return (Of(PolicyStatus.Published), Of(PolicyStatus.Draft), Of(PolicyStatus.Archived));
    }

    /// <inheritdoc />
    public async Task<int> CountToAcknowledgeAsync(int companyId, int employeeId, CancellationToken cancellationToken = default) =>
        await ToAcknowledge(_dbContext.Set<Policy>().AsNoTracking().Where(p => p.CompanyId == companyId), employeeId).CountAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, DateTimeOffset>> GetAcknowledgedAtAsync(int employeeId, IReadOnlyCollection<int> versionIds,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PolicyAcknowledgment>().AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && versionIds.Contains(a.PolicyVersionId))
            .ToDictionaryAsync(a => a.PolicyVersionId, a => a.AcknowledgedAt, cancellationToken);

    /// <inheritdoc />
    public async Task<PolicyAcknowledgment?> GetLatestAcknowledgmentAsync(int policyId, int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PolicyAcknowledgment>().AsNoTracking()
            .Include(a => a.PolicyVersion)
            .Where(a => a.PolicyId == policyId && a.EmployeeId == employeeId)
            .OrderByDescending(a => a.PolicyVersion.Number)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, int>> CountAcknowledgedAsync(int companyId, IReadOnlyCollection<int> versionIds, CancellationToken cancellationToken = default)
    {
        var employees = CurrentEmployees(companyId).Select(e => e.Id);
        return await _dbContext.Set<PolicyAcknowledgment>().AsNoTracking()
            .Where(a => versionIds.Contains(a.PolicyVersionId) && employees.Contains(a.EmployeeId))
            .GroupBy(a => a.PolicyVersionId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> CountAudienceAsync(int companyId, CancellationToken cancellationToken = default) =>
        await CurrentEmployees(companyId).CountAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<bool> HasAcknowledgedAsync(int versionId, int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PolicyAcknowledgment>().AnyAsync(a => a.PolicyVersionId == versionId && a.EmployeeId == employeeId, cancellationToken);

    /// <inheritdoc />
    public async Task AddAcknowledgmentAsync(PolicyAcknowledgment acknowledgment, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PolicyAcknowledgment>().AddAsync(acknowledgment, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<PolicyAcknowledgmentEntry> Items, int TotalCount)> GetAcknowledgmentsAsync(int companyId, int versionId,
        PolicyAcknowledgmentFilter? filter, int? departmentId, string? searchTerm, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var employees = CurrentEmployees(companyId);
        if (departmentId.HasValue) employees = employees.Where(e => e.DepartmentId == departmentId.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            employees = employees.Where(e => (e.FirstName + " " + e.LastName).ToLower().Contains(term) || e.EmployeeCode.ToLower().Contains(term));
        }

        var acknowledgments = _dbContext.Set<PolicyAcknowledgment>().AsNoTracking().Where(a => a.PolicyVersionId == versionId);
        // Filtered and sorted as an anonymous shape EF can translate; mapped to the entry once read.
        var rows = employees.Select(e => new
        {
            e.Id, e.Uuid, e.FirstName, e.LastName, e.EmployeeCode,
            DepartmentName = e.Department != null ? e.Department.Name : null,
            AcknowledgedAt = acknowledgments.Where(a => a.EmployeeId == e.Id).Select(a => (DateTimeOffset?)a.AcknowledgedAt).FirstOrDefault(),
        });
        if (filter == PolicyAcknowledgmentFilter.Acknowledged) rows = rows.Where(r => r.AcknowledgedAt != null);
        else if (filter == PolicyAcknowledgmentFilter.Pending) rows = rows.Where(r => r.AcknowledgedAt == null);

        var total = await rows.CountAsync(cancellationToken);
        // Who has not acknowledged comes first, by name; then the latest acknowledgments.
        var page = await rows
            .OrderBy(r => r.AcknowledgedAt != null).ThenByDescending(r => r.AcknowledgedAt).ThenBy(r => r.FirstName).ThenBy(r => r.LastName).ThenBy(r => r.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        var items = page.Select(r => new PolicyAcknowledgmentEntry(r.Uuid, r.FirstName, r.LastName, r.EmployeeCode, r.DepartmentName, r.AcknowledgedAt)).ToList();
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<PolicyVersion?> GetVersionAsync(int versionId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<PolicyVersion>().AsNoTracking().Include(v => v.Policy).FirstOrDefaultAsync(v => v.Id == versionId, cancellationToken);
}
