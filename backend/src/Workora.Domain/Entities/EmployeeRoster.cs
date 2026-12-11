using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// An employee on a <see cref="ShiftRoster"/> from a start date: the cycle day worked on that date is
/// <see cref="StartDayIndex"/>. Its shifts are written out as shift assignments up to <see cref="FilledUntil"/>.
/// A cancelled one (ended before it started) is no longer active.
/// </summary>
public class EmployeeRoster : TenantAuditableEntity, ICompanyScoped
{
    private EmployeeRoster() { }

    /// <summary>The employee's company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The employee on the roster.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>The employee on the roster.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>The roster followed.</summary>
    public int ShiftRosterId { get; private set; }

    /// <summary>The roster followed.</summary>
    public ShiftRoster ShiftRoster { get; private set; } = null!;

    /// <summary>The first day on the roster.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>The cycle day worked on <see cref="StartDate"/>, from 0.</summary>
    public int StartDayIndex { get; private set; }

    /// <summary>The last day on the roster, or null while it runs on.</summary>
    public DateOnly? EndDate { get; private set; }

    /// <summary>The last day whose shift has been written out as an assignment.</summary>
    public DateOnly FilledUntil { get; private set; }

    /// <summary>Puts an employee on a roster; nothing is filled yet.</summary>
    /// <param name="companyId">The employee's company.</param>
    /// <param name="employeeId">The employee.</param>
    /// <param name="shiftRosterId">The roster.</param>
    /// <param name="startDate">The first day on the roster.</param>
    /// <param name="startDayIndex">The cycle day worked on the start date, from 0.</param>
    public static EmployeeRoster Create(int companyId, int employeeId, int shiftRosterId, DateOnly startDate, int startDayIndex) => new()
    {
        CompanyId = companyId,
        EmployeeId = employeeId,
        ShiftRosterId = shiftRosterId,
        StartDate = startDate,
        StartDayIndex = startDayIndex,
        FilledUntil = startDate.AddDays(-1),
        IsActive = true
    };

    /// <summary>Whether the employee is on this roster on <paramref name="date"/>.</summary>
    public bool Covers(DateOnly date) => IsActive && StartDate <= date && (EndDate == null || date <= EndDate.Value);

    /// <summary>Whether the roster still runs on or after <paramref name="date"/>.</summary>
    public bool RunsOnOrAfter(DateOnly date) => IsActive && (EndDate == null || EndDate.Value >= date);

    /// <summary>Notes that the shifts up to <paramref name="until"/> are written out.</summary>
    public void MarkFilled(DateOnly until)
    {
        if (until > FilledUntil)
        {
            FilledUntil = until;
        }
    }

    /// <summary>
    /// Ends the roster after <paramref name="endDate"/>. An end before the start date ends it the day before it starts, which
    /// cancels it.
    /// </summary>
    public void End(DateOnly endDate)
    {
        var dayBefore = StartDate.AddDays(-1);
        EndDate = endDate < dayBefore ? dayBefore : endDate;
        if (FilledUntil > EndDate.Value)
        {
            FilledUntil = EndDate.Value;
        }

        if (EndDate.Value < StartDate)
        {
            IsActive = false;
        }
    }
}
