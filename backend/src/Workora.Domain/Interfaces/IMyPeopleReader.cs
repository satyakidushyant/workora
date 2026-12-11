using Workora.Domain.Entities;

namespace Workora.Domain.Interfaces;

/// <summary>
/// Reads the employee dashboard's people widgets (FR-AC.11) with no tracking. "Active" means an employee who is active and has not
/// resigned or been terminated; the tenant and company filters and row-level security keep every read to the caller's organization.
/// </summary>
public interface IMyPeopleReader
{
    /// <summary>Active employees of the company whose birthday or joining day falls in one of the given months.</summary>
    /// <param name="companyId">The company.</param>
    /// <param name="months">The months (1-12) to look in.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The employees with their dates.</returns>
    Task<IReadOnlyList<PeopleDatesRow>> PeopleDatesAsync(int companyId, IReadOnlyCollection<int> months, CancellationToken cancellationToken = default);

    /// <summary>
    /// Active employees of the company (of <paramref name="branchId"/> when given, other than <paramref name="exceptEmployeeId"/>) on approved
    /// leave covering <paramref name="today"/>, then those who checked in at a field visit between <paramref name="fieldFrom"/> and
    /// <paramref name="fieldTo"/>; each person once (leave first), by name, at most <paramref name="take"/>.
    /// </summary>
    /// <param name="companyId">The company.</param>
    /// <param name="branchId">The branch to keep to, or null.</param>
    /// <param name="exceptEmployeeId">The caller's employee, left out.</param>
    /// <param name="today">The day.</param>
    /// <param name="fieldFrom">Start of the day, UTC.</param>
    /// <param name="fieldTo">Start of the next day, UTC.</param>
    /// <param name="take">Most to return.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The colleagues out today.</returns>
    Task<IReadOnlyList<OutTodayRow>> OutTodayAsync(int companyId, int? branchId, int? exceptEmployeeId, DateOnly today, DateTimeOffset fieldFrom,
        DateTimeOffset fieldTo, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// The company's holidays from <paramref name="from"/> on, by date: company-wide ones and, when <paramref name="branchId"/> is given, that
    /// branch's.
    /// </summary>
    /// <param name="companyId">The company.</param>
    /// <param name="branchId">The branch, or null for company-wide holidays only.</param>
    /// <param name="from">The first day.</param>
    /// <param name="take">Most to return.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The holidays.</returns>
    Task<IReadOnlyList<Holiday>> UpcomingHolidaysAsync(int companyId, int? branchId, DateOnly from, int take, CancellationToken cancellationToken = default);

    /// <summary>An employee's own latest leave requests, the latest first day first.</summary>
    /// <param name="employeeId">The employee.</param>
    /// <param name="take">Most to return.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The requests.</returns>
    Task<IReadOnlyList<RecentLeaveRow>> RecentLeavesAsync(int employeeId, int take, CancellationToken cancellationToken = default);
}
