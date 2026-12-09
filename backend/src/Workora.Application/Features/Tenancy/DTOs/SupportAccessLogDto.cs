namespace Workora.Application.Features.Tenancy.DTOs;

/// <summary>
/// One support-mode audit row shown to the tenant.
/// </summary>
/// <param name="Action">SupportAccess or SupportWrite.</param>
/// <param name="ActorEmail">The platform user's email.</param>
/// <param name="Details">Method, path, reason and write flag (JSON).</param>
/// <param name="IpAddress">The client IP address.</param>
/// <param name="Timestamp">When it happened.</param>
/// <param name="Uuid">The audit row, so lists can tell rows of the same moment apart.</param>
public sealed record SupportAccessLogDto(string Action, string? ActorEmail, string? Details, string? IpAddress, DateTimeOffset Timestamp, Guid Uuid);
