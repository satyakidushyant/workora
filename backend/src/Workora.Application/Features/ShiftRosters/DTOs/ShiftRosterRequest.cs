namespace Workora.Application.Features.ShiftRosters.DTOs;

/// <summary>Body for creating or changing a roster.</summary>
/// <param name="Name">The roster name.</param>
/// <param name="Description">Optional notes.</param>
/// <param name="Days">The shift uuid of each cycle day in order; null for a day off.</param>
public record ShiftRosterRequest(string Name, string? Description, List<Guid?> Days);
