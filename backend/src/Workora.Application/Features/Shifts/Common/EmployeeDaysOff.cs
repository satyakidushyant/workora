using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Leave.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Shifts.Common;

/// <inheritdoc />
public sealed class EmployeeDaysOff : IEmployeeDaysOff
{
    private readonly IShiftRosterRepository _rosters;
    private readonly IGenericRepository<SystemSetting> _settings;
    private readonly IWeeklyOffPolicyRepository _weeklyOffPolicies;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmployeeDaysOff"/> class.
    /// </summary>
    public EmployeeDaysOff(IShiftRosterRepository rosters, IGenericRepository<SystemSetting> settings, IWeeklyOffPolicyRepository weeklyOffPolicies)
    {
        _rosters = rosters;
        _settings = settings;
        _weeklyOffPolicies = weeklyOffPolicies;
    }

    /// <inheritdoc />
    public async Task<Func<int, DateOnly, bool>> ForAsync(int companyId, IReadOnlyCollection<Employee> employees, DateOnly from, DateOnly to,
        CancellationToken cancellationToken)
    {
        var branchOf = new Dictionary<int, int>();
        foreach (var employee in employees)
        {
            branchOf[employee.Id] = employee.BranchId;
        }

        var weeklyOffs = new Dictionary<int, WeeklyOff>();
        foreach (var branchId in branchOf.Values.Distinct())
        {
            (weeklyOffs[branchId], _) = await WeeklyOffResolver.ResolveAsync(_settings, _weeklyOffPolicies, companyId, branchId, cancellationToken);
        }

        var rosters = branchOf.Count == 0 || to < from
            ? new List<EmployeeRoster>()
            : await _rosters.GetOverlappingAsync(companyId, branchOf.Keys.ToList(), from, to, cancellationToken);
        var cycles = rosters.ToDictionary(r => r, r => r.ShiftRoster.ShiftIds);
        var byEmployee = rosters.GroupBy(r => r.EmployeeId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.StartDate).ToList());

        return (employeeId, date) =>
        {
            if (!branchOf.TryGetValue(employeeId, out var branchId))
            {
                return false;
            }

            if (byEmployee.TryGetValue(employeeId, out var own) && own.FirstOrDefault(r => r.Covers(date)) is { } roster)
            {
                return RosterCycle.ShiftOn(cycles[roster], roster.StartDate, roster.StartDayIndex, date) == null;
            }

            return weeklyOffs[branchId].IsOff(date);
        };
    }
}
