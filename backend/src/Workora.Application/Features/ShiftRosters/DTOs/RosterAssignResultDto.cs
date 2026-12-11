namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>What putting employees on a roster did.</summary>
/// <param name="Assigned">How many employees were put on it.</param>
/// <param name="FilledUntil">The last day their shifts are written out to.</param>
public record RosterAssignResultDto(int Assigned, DateOnly FilledUntil);
