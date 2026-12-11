using Workora.Application.Features.Shifts.Common;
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

    /// <summary>Which of the given days are the employee's days off (their roster's, else their branch's weekly off) or holidays of their branch.</summary>
    Task<IReadOnlySet<(int EmployeeId, DateOnly Date)>> DaysOffAsync(int companyId, IEnumerable<(Employee Employee, DateOnly Date)> days, CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class LossOfPayReader : ILossOfPayReader
{
    private readonly ILeaveRequestRepository _leaves;
    private readonly IAttendanceRepository _attendance;
    private readonly IHolidayRepository _holidays;
    private readonly IEmployeeDaysOff _daysOff;

    /// <summary>
    /// Initializes a new instance of the <see cref="LossOfPayReader"/> class.
    /// </summary>
    public LossOfPayReader(ILeaveRequestRepository leaves, IAttendanceRepository attendance, IHolidayRepository holidays, IEmployeeDaysOff daysOff)
    {
        _leaves = leaves;
        _attendance = attendance;
        _holidays = holidays;
        _daysOff = daysOff;
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<(int EmployeeId, DateOnly Date)>> DaysOffAsync(int companyId, IEnumerable<(Employee Employee, DateOnly Date)> days, CancellationToken cancellationToken)
    {
        var list = days.ToList();
        var off = new HashSet<(int EmployeeId, DateOnly Date)>();
        if (list.Count == 0)
        {
            return off;
        }

        var employees = list.Select(d => d.Employee).DistinctBy(e => e.Id).ToList();
        var isDayOff = await _daysOff.ForAsync(companyId, employees, list.Min(d => d.Date), list.Max(d => d.Date), cancellationToken);
        var holidays = new Dictionary<(int BranchId, int Year), HashSet<DateOnly>>();
        foreach (var (emp, date) in list)
        {
            if (!holidays.TryGetValue((emp.BranchId, date.Year), out var dates))
            {
                dates = (await _holidays.GetHolidaysAsync(date.Year, emp.BranchId, companyId, cancellationToken)).Select(h => h.Date).ToHashSet();
                holidays[(emp.BranchId, date.Year)] = dates;
            }

            if (dates.Contains(date) || isDayOff(emp.Id, date))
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

        var withAny = employees.Where(e => leaves[e.Id].Any() || marks[e.Id].Any()).ToList();
        var isDayOff = withAny.Count == 0
            ? (_, _) => false
            : await _daysOff.ForAsync(companyId, withAny, first, last, cancellationToken);
        var calendars = new Dictionary<int, IReadOnlySet<DateOnly>>();
        var result = new Dictionary<int, decimal>();
        foreach (var emp in employees)
        {
            if (!leaves[emp.Id].Any() && !marks[emp.Id].Any())
            {
                result[emp.Id] = 0m;
                continue;
            }

            if (!calendars.TryGetValue(emp.BranchId, out var holidays))
            {
                holidays = (await _holidays.GetHolidaysAsync(year, emp.BranchId, companyId, cancellationToken)).Select(h => h.Date).ToHashSet();
                calendars[emp.BranchId] = holidays;
            }

            var from = emp.HireDate > first ? emp.HireDate : first;
            var to = emp.TerminationDate.HasValue && emp.TerminationDate.Value < last ? emp.TerminationDate.Value : last;
            result[emp.Id] = LossOfPay.Days(
                from,
                to,
                leaves[emp.Id].Select(l => new LossOfPay.Leave(l.StartDate, l.EndDate, l.DaysCount, l.LeaveType?.IsPaid ?? true)),
                marks[emp.Id].Select(a => new LossOfPay.Mark(a.AttendanceDate, a.Status)),
                holidays,
                day => isDayOff(emp.Id, day));
        }

        return result;
    }
}
