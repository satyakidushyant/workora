using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// One day of a <see cref="ShiftRoster"/> cycle: the shift worked that day, or none on a day off.
/// </summary>
public class ShiftRosterDay : TenantEntity
{
    private ShiftRosterDay() { }

    /// <summary>The roster the day belongs to.</summary>
    public int ShiftRosterId { get; private set; }

    /// <summary>The day's place in the cycle, from 0.</summary>
    public int DayIndex { get; private set; }

    /// <summary>The shift worked that day; null on a day off.</summary>
    public int? ShiftId { get; private set; }

    /// <summary>The shift worked that day.</summary>
    public Shift? Shift { get; private set; }

    /// <summary>Creates a cycle day.</summary>
    /// <param name="dayIndex">The day's place in the cycle, from 0.</param>
    /// <param name="shiftId">The shift, or null for a day off.</param>
    public static ShiftRosterDay Create(int dayIndex, int? shiftId) => new()
    {
        DayIndex = dayIndex,
        ShiftId = shiftId,
        IsActive = true
    };

    /// <summary>Changes the shift of the day (null for a day off).</summary>
    public void SetShift(int? shiftId) => ShiftId = shiftId;
}
