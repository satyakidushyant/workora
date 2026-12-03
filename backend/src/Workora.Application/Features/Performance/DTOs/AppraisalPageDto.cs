namespace Workora.Application.Features.Performance.DTOs;

/// <summary>Reviews in a list.</summary>
public record AppraisalPageDto(IReadOnlyList<AppraisalDto> Items, int TotalCount, int PageNumber, int PageSize);
