using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>
/// Repository for the onboarding checklist and the onboardings of new joiners.
/// </summary>
public class OnboardingRepository : GenericRepository<Onboarding>, IOnboardingRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OnboardingRepository"/> class.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    public OnboardingRepository(AppDbContext dbContext) : base(dbContext) { }

    private IQueryable<Onboarding> WithDetail() =>
        _dbContext.Set<Onboarding>()
            .Include(o => o.Employee).ThenInclude(e => e.Department)
            .Include(o => o.Employee).ThenInclude(e => e.Designation)
            .Include(o => o.Items)
            .AsSplitQuery();

    /// <inheritdoc />
    public async Task<IReadOnlyList<OnboardingChecklist>> GetChecklistAsync(int companyId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OnboardingChecklist>().AsNoTracking()
            .Where(c => c.CompanyId == companyId && c.IsActive)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<OnboardingChecklist?> GetChecklistItemAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OnboardingChecklist>().FirstOrDefaultAsync(c => c.Id == id && c.IsActive, cancellationToken);

    /// <inheritdoc />
    public async Task AddChecklistItemAsync(OnboardingChecklist item, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OnboardingChecklist>().AddAsync(item, cancellationToken);

    /// <inheritdoc />
    public async Task<int> NextChecklistSortOrderAsync(int companyId, CancellationToken cancellationToken = default) =>
        (await _dbContext.Set<OnboardingChecklist>().AsNoTracking()
            .Where(c => c.CompanyId == companyId && c.IsActive)
            .MaxAsync(c => (int?)c.SortOrder, cancellationToken) ?? 0) + 1;

    /// <inheritdoc />
    public async Task<Onboarding?> GetDetailAsync(int id, CancellationToken cancellationToken = default) =>
        await WithDetail().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<Onboarding?> GetForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await WithDetail().Where(o => o.EmployeeId == employeeId)
            .OrderBy(o => o.Status == OnboardingStatus.Cancelled ? 1 : 0).ThenByDescending(o => o.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<bool> HasLiveAsync(int employeeId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Onboarding>().AsNoTracking()
            .AnyAsync(o => o.EmployeeId == employeeId && o.Status != OnboardingStatus.Cancelled, cancellationToken);

    /// <inheritdoc />
    public async Task<int?> GetOnboardingIdOfItemAsync(int itemId, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<OnboardingItem>().AsNoTracking()
            .Where(i => i.Id == itemId).Select(i => (int?)i.OnboardingId)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<Onboarding> Items, int TotalCount)> GetPagedAsync(int companyId, OnboardingStatus? status, bool overdueOnly, string? searchTerm, DateOnly today, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Set<Onboarding>().AsNoTracking().Where(o => o.CompanyId == companyId);
        if (status.HasValue) q = q.Where(o => o.Status == status.Value);
        if (overdueOnly)
        {
            q = q.Where(o => o.Status == OnboardingStatus.InProgress && o.Items.Any(i =>
                (i.Status == OnboardingItemStatus.Pending || i.Status == OnboardingItemStatus.Submitted) && i.DueDate < today));
        }
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            q = q.Where(o => (o.Employee.FirstName + " " + o.Employee.LastName).ToLower().Contains(term)
                || o.Employee.EmployeeCode.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .Include(o => o.Employee).ThenInclude(e => e.Department)
            .Include(o => o.Employee).ThenInclude(e => e.Designation)
            .Include(o => o.Items)
            .AsSplitQuery()
            .OrderBy(o => o.Status == OnboardingStatus.InProgress ? 0 : o.Status == OnboardingStatus.Completed ? 1 : 2)
            .ThenBy(o => o.Status == OnboardingStatus.InProgress ? o.StartDate : DateOnly.MaxValue)
            .ThenByDescending(o => o.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(int InProgress, int Overdue, int DocumentsToCheck, int CompletedSince)> CountAsync(int companyId, DateOnly today, DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        var onboardings = _dbContext.Set<Onboarding>().AsNoTracking().Where(o => o.CompanyId == companyId);
        var live = onboardings.Where(o => o.Status == OnboardingStatus.InProgress);
        var inProgress = await live.CountAsync(cancellationToken);
        var overdue = await live.CountAsync(o => o.Items.Any(i =>
            (i.Status == OnboardingItemStatus.Pending || i.Status == OnboardingItemStatus.Submitted) && i.DueDate < today), cancellationToken);
        var toCheck = await live.SelectMany(o => o.Items).CountAsync(i => i.Status == OnboardingItemStatus.Submitted, cancellationToken);
        var sinceUtc = since.ToUniversalTime();
        var completed = await onboardings.CountAsync(o => o.Status == OnboardingStatus.Completed && o.CompletedAt >= sinceUtc, cancellationToken);
        return (inProgress, overdue, toCheck, completed);
    }
}
