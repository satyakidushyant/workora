namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>
/// Recent activity feed item.
/// </summary>
public record RecentActivityDto(
    Guid Id,
    string? ActorEmail,
    string Action,
    string EntityName,
    string? EntityId,
    DateTimeOffset Timestamp);
