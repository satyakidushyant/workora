using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Leave.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Reads a month's approved leave and absences for a company and works out each employee's loss-of-pay days.
/// </summary>
public interface ILossOfPayReader
{
    /// <summary>
    /// Loss-of-pay days by employee for the month, within each employee's days employed.
    /// </summary>
    Task<IReadOnlyDictionary<int, decimal>> ForMonthAsync(int companyId, int year, int month, IReadOnlyCollection<Employee> employees, CancellationToken cancellationToken);

    /// <summary>Which of the given days are weekly days off or holidays of the employee's branch.</summary>
    Task<IReadOnlySet<(int EmployeeId, DateOnly Date)>> DaysOffAsync(int companyId, IEnumerable<(Employee Employee, DateOnly Date)> days, CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class LossOfPayReader : ILossOfPayReader
{
    private readonly ILeaveRequestRepository _leaves;
    private readonly IAttendanceRepository _attendance;
    private readonly IHolidayRepository _holidays;
    private readonly IGenericRepository<SystemSetting> _settings;
    private readonly IWeeklyOffPolicyRepository _weeklyOffPolicies;

    /// <summary>
    /// Initializes a new instance of the <see cref="LossOfPayReader"/> class.
    /// </summary>
    public LossOfPayReader(ILeaveRequestRepository leaves, IAttendanceRepository attendance, IHolidayRepository holidays,
        IGenericRepository<SystemSetting> settings, IWeeklyOffPolicyRepository weeklyOffPolicies)
    {
        _leaves = leaves;
        _attendance = attendance;
        _holidays = holidays;
        _settings = settings;
        _weeklyOffPolicies = weeklyOffPolicies;
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<(int EmployeeId, DateOnly Date)>> DaysOffAsync(int companyId, IEnumerable<(Employee Employee, DateOnly Date)> days, CancellationToken cancellationToken)
    {
        var holidays = new Dictionary<(int BranchId, int Year), HashSet<DateOnly>>();
        var weeklyOffs = new Dictionary<int, WeeklyOff>();
        var off = new HashSet<(int EmployeeId, DateOnly Date)>();
        foreach (var (emp, date) in days)
        {
            if (!holidays.TryGetValue((emp.BranchId, date.Year), out var dates))
            {
                dates = (await _holidays.GetHolidaysAsync(date.Year, emp.BranchId, companyId, cancellationToken)).Select(h => h.Date).ToHashSet();
                holidays[(emp.BranchId, date.Year)] = dates;
            }

            if (!weeklyOffs.TryGetValue(emp.BranchId, out var weeklyOff))
            {
                (weeklyOff, _) = await WeeklyOffResolver.ResolveAsync(_settings, _weeklyOffPolicies, companyId, emp.BranchId, cancellationToken);
                weeklyOffs[emp.BranchId] = weeklyOff;
            }

            if (dates.Contains(date) || weeklyOff.IsOff(date))
            {
                off.Add((emp.Id, date));
            }
        }

        return off;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, decimal>> ForMonthAsync(int companyId, int year, int month, IReadOnlyCollection<Employee> employees, CancellationToken cancellationToken)
    {
        var first = new DateOnly(year, month, 1);
        var last = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var leaves = (await _leaves.GetCalendarListAsync(first, last, null, companyId, false, cancellationToken))
            .ToLookup(l => l.EmployeeId);
        var marks = (await _attendance.GetAbsencesAsync(companyId, first, last, cancellationToken))
            .ToLookup(a => a.EmployeeId);

        var calendars = new Dictionary<int, (IReadOnlySet<DateOnly> Holidays, WeeklyOff WeeklyOff)>();
        var result = new Dictionary<int, decimal>();
        foreach (var emp in employees)
        {
            if (!leaves[emp.Id].Any() && !marks[emp.Id].Any())
            {
                result[emp.Id] = 0m;
                continue;
            }

            if (!calendars.TryGetValue(emp.BranchId, out var calendar))
            {
                var holidays = (await _holidays.GetHolidaysAsync(year, emp.BranchId, companyId, cancellationToken)).Select(h => h.Date).ToHashSet();
                var (weeklyOff, _) = await WeeklyOffResolver.ResolveAsync(_settings, _weeklyOffPolicies, companyId, emp.BranchId, cancellationToken);
                calendar = (holidays, weeklyOff);
                calendars[emp.BranchId] = calendar;
            }

            var from = emp.HireDate > first ? emp.HireDate : first;
            var to = emp.TerminationDate.HasValue && emp.TerminationDate.Value < last ? emp.TerminationDate.Value : last;
            result[emp.Id] = LossOfPay.Days(
                from,
                to,
                leaves[emp.Id].Select(l => new LossOfPay.Leave(l.StartDate, l.EndDate, l.DaysCount, l.LeaveType?.IsPaid ?? true)),
                marks[emp.Id].Select(a => new LossOfPay.Mark(a.AttendanceDate, a.Status)),
                calendar.Holidays,
                calendar.WeeklyOff);
        }

        return result;
    }
}
