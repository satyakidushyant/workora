using Workora.Domain.Common;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A rotating shift pattern of a company: a cycle of days, each with a shift or off (for example four day shifts, two off,
/// four night shifts, two off). Employees are put on it with an <see cref="EmployeeRoster"/>.
/// </summary>
public class ShiftRoster : TenantAuditableEntity, ICompanyScoped
{
    private readonly List<ShiftRosterDay> _days = new();

    private ShiftRoster() { }

    /// <summary>The company that owns the roster.</summary>
    public int CompanyId { get; private set; }

    /// <summary>A name HR recognises, unique in the company.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Optional notes.</summary>
    public string? Description { get; private set; }

    /// <summary>How many days the cycle has.</summary>
    public int CycleDays { get; private set; }

    /// <summary>The days of the cycle.</summary>
    public IReadOnlyCollection<ShiftRosterDay> Days => _days.AsReadOnly();

    /// <summary>The shift of each cycle day in order (null on a day off).</summary>
    public IReadOnlyList<int?> ShiftIds => _days.OrderBy(d => d.DayIndex).Select(d => d.ShiftId).ToList();

    /// <summary>Creates a roster with its cycle.</summary>
    /// <param name="companyId">The owning company.</param>
    /// <param name="name">The roster name.</param>
    /// <param name="description">Optional notes.</param>
    /// <param name="days">The shift of each cycle day, null for a day off.</param>
    public static ShiftRoster Create(int companyId, string name, string? description, IReadOnlyList<int?> days)
    {
        var roster = new ShiftRoster { CompanyId = companyId, IsActive = true };
        roster.Update(name, description);
        roster.SetDays(days);
        return roster;
    }

    /// <summary>Changes the name and description.</summary>
    public void Update(string name, string? description)
    {
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    /// <summary>Whether <paramref name="days"/> is the same cycle as the current one.</summary>
    public bool HasDays(IReadOnlyList<int?> days) => ShiftIds.SequenceEqual(days);

    /// <summary>Replaces the cycle. Existing days are changed in place, extra ones added and surplus ones removed.</summary>
    public void SetDays(IReadOnlyList<int?> days)
    {
        if (days.Count is < RosterLimits.MinCycleDays or > RosterLimits.MaxCycleDays)
        {
            throw new DomainException(string.Format(ShiftRosterMessages.CycleLengthFormat, RosterLimits.MinCycleDays, RosterLimits.MaxCycleDays));
        }

        if (days.All(d => d == null))
        {
            throw new DomainException(ShiftRosterMessages.NeedsWorkingDay);
        }

        _days.RemoveAll(d => d.DayIndex >= days.Count);
        for (var i = 0; i < days.Count; i++)
        {
            var day = _days.FirstOrDefault(d => d.DayIndex == i);
            if (day == null)
            {
                _days.Add(ShiftRosterDay.Create(i, days[i]));
            }
            else
            {
                day.SetShift(days[i]);
            }
        }

        CycleDays = days.Count;
    }

    /// <summary>Soft-deletes the roster.</summary>
    public void Delete(DateTimeOffset at)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAt = at;
    }
}
