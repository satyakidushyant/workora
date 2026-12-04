namespace Workora.Application.Features.Policies.DTOs;

/// <summary>A page of policies with the headline numbers.</summary>
public record PolicyPageDto(IReadOnlyList<PolicyListItemDto> Items, int TotalCount, int PageNumber, int PageSize, PolicyCountsDto Counts);
