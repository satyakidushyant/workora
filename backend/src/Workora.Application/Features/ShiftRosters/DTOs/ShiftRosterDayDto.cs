using Workora.Domain.Entities;

namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>One day of a roster's cycle.</summary>
/// <param name="Day">The day of the cycle, from 1.</param>
/// <param name="ShiftId">The uuid of the shift worked; null on a day off.</param>
/// <param name="ShiftCode">The shift's code.</param>
/// <param name="ShiftName">The shift's name.</param>
public record ShiftRosterDayDto(int Day, Guid? ShiftId, string? ShiftCode, string? ShiftName)
{
    /// <summary>Maps a cycle day.</summary>
    public static ShiftRosterDayDto From(ShiftRosterDay d) => new(d.DayIndex + 1, d.Shift?.Uuid, d.Shift?.Code, d.Shift?.Name);
}
