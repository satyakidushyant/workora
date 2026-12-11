using Microsoft.EntityFrameworkCore;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Persistence.Repositories;

/// <summary>Reads the employee dashboard's people widgets with no tracking; each read is one bounded query.</summary>
public class MyPeopleReader : IMyPeopleReader
{
    private readonly AppDbContext _dbContext;

    /// <summary>Initializes a new instance of the <see cref="MyPeopleReader"/> class.</summary>
    /// <param name="dbContext">The database context.</param>
    public MyPeopleReader(AppDbContext dbContext) => _dbContext = dbContext;

    private IQueryable<Employee> Active(int companyId) =>
        _dbContext.Set<Employee>().Where(e => e.CompanyId == companyId && e.IsActive
            && e.EmploymentStatus != EmploymentStatus.Resigned && e.EmploymentStatus != EmploymentStatus.Terminated);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PeopleDatesRow>> PeopleDatesAsync(int companyId, IReadOnlyCollection<int> months,
        CancellationToken cancellationToken = default) =>
        await Active(companyId).AsNoTracking()
            .Where(e => months.Contains(e.DateOfBirth.Month) || months.Contains(e.HireDate.Month))
            .Select(e => new PeopleDatesRow(e.Uuid, e.FirstName, e.LastName, e.Designation.Title, e.DateOfBirth, e.HireDate))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OutTodayRow>> OutTodayAsync(int companyId, int? branchId, int? exceptEmployeeId, DateOnly today,
        DateTimeOffset fieldFrom, DateTimeOffset fieldTo, int take, CancellationToken cancellationToken = default)
    {
        var people = Active(companyId).Where(e => (branchId == null || e.BranchId == branchId) && (exceptEmployeeId == null || e.Id != exceptEmployeeId));
        var leaves = _dbContext.Set<LeaveRequest>().Where(l => l.Status == LeaveRequestStatus.Approved && l.StartDate <= today && l.EndDate >= today);
        var visits = _dbContext.Set<FieldVisit>().Where(v => v.CompanyId == companyId && v.CheckInTime >= fieldFrom && v.CheckInTime < fieldTo);

        // One row per person, each with a correlated lookup of what they are doing.
        var onLeave = await people.AsNoTracking()
            .Where(e => leaves.Any(l => l.EmployeeId == e.Id))
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName).ThenBy(e => e.Id)
            .Take(take)
            .Select(e => new OutTodayRow(e.Id, e.Uuid, e.FirstName, e.LastName, e.Designation.Title, OutOfOfficeReason.Leave,
                leaves.Where(l => l.EmployeeId == e.Id).OrderBy(l => l.StartDate).Select(l => l.LeaveType.Name).FirstOrDefault(), null, null))
            .ToListAsync(cancellationToken);

        var inField = await people.AsNoTracking()
            .Where(e => visits.Any(v => v.EmployeeId == e.Id) && !leaves.Any(l => l.EmployeeId == e.Id))
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName).ThenBy(e => e.Id)
            .Take(take)
            .Select(e => new OutTodayRow(e.Id, e.Uuid, e.FirstName, e.LastName, e.Designation.Title, OutOfOfficeReason.Field, null,
                visits.Where(v => v.EmployeeId == e.Id).OrderByDescending(v => v.CheckInTime).Select(v => v.VisitPurpose).FirstOrDefault(),
                visits.Where(v => v.EmployeeId == e.Id).OrderByDescending(v => v.CheckInTime).Select(v => v.ClientName).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return onLeave.Concat(inField)
            .OrderBy(r => r.FirstName, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.LastName, StringComparer.OrdinalIgnoreCase)
            .Take(take)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Holiday>> UpcomingHolidaysAsync(int companyId, int? branchId, DateOnly from, int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Set<Holiday>().AsNoTracking()
            .Where(h => h.CompanyId == companyId && h.Date >= from && (h.BranchId == null || (branchId != null && h.BranchId == branchId)))
            .OrderBy(h => h.Date).ThenBy(h => h.Name)
            .Take(take)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecentLeaveRow>> RecentLeavesAsync(int employeeId, int take, CancellationToken cancellationToken = default) =>
        await _dbContext.Set<LeaveRequest>().AsNoTracking()
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.StartDate).ThenByDescending(l => l.Id)
            .Take(take)
            .Select(l => new RecentLeaveRow(l.Id, l.Uuid, l.LeaveType.Code, l.LeaveType.Name, l.StartDate, l.EndDate, l.DaysCount, l.Status))
            .ToListAsync(cancellationToken);
}
