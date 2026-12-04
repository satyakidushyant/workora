namespace Workora.Application.Features.Policies.DTOs;

/// <summary>A page of the acknowledgment report of the version in force, with how many of the current employees acknowledged it (FR-35.3).</summary>
public record PolicyAcknowledgmentPageDto(IReadOnlyList<PolicyAcknowledgmentRowDto> Items, int TotalCount, int PageNumber, int PageSize,
    int VersionNumber, int Acknowledged, int Audience);
