namespace Workora.Application.Features.Shifts.Common;

/// <summary>
/// Consecutive days of a roster on the same shift: one shift assignment from <paramref name="From"/> to <paramref name="To"/>.
/// </summary>
/// <param name="ShiftId">The shift worked.</param>
/// <param name="From">The first day.</param>
/// <param name="To">The last day.</param>
public sealed record RosterRun(int ShiftId, DateOnly From, DateOnly To);
