using Workora.Domain.Entities;

namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>A rotating roster with its cycle.</summary>
/// <param name="Uuid">The roster's id in links.</param>
/// <param name="Name">The roster name.</param>
/// <param name="Description">Optional notes.</param>
/// <param name="CycleDays">How many days the cycle has.</param>
/// <param name="Days">The cycle days in order.</param>
/// <param name="Employees">How many employees are on it today or later.</param>
/// <param name="IsActive">Whether the roster is active.</param>
/// <param name="CreatedAt">When it was created.</param>
public record ShiftRosterDto(Guid Uuid, string Name, string? Description, int CycleDays, List<ShiftRosterDayDto> Days, int Employees, bool IsActive,
    DateTimeOffset CreatedAt)
{
    /// <summary>Maps a roster with its days (and their shifts, when loaded).</summary>
    public static ShiftRosterDto From(ShiftRoster r, int employees) => new(r.Uuid, r.Name, r.Description, r.CycleDays,
        r.Days.OrderBy(d => d.DayIndex).Select(ShiftRosterDayDto.From).ToList(), employees, r.IsActive, r.CreatedAt);
}
