namespace Workora.Application.Features.Authentication.DTOs;

/// <summary>
/// A company in a session's company list.
/// </summary>
public record CompanySummaryDto(Guid Uuid, string Code, string Name, bool IsDefault);
