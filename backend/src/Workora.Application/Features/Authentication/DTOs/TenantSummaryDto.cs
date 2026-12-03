namespace Workora.Application.Features.Authentication.DTOs;

/// <summary>
/// The organization (tenant) of a session.
/// </summary>
public record TenantSummaryDto(Guid Uuid, string Code, string Name, string Status);
