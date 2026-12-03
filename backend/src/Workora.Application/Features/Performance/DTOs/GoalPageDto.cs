namespace Workora.Application.Features.Performance.DTOs;

/// <summary>Goals in a list.</summary>
public record GoalPageDto(IReadOnlyList<GoalDto> Items, int TotalCount, int PageNumber, int PageSize);
