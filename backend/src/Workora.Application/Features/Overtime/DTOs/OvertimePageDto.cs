namespace Workora.Application.Features.Overtime.DTOs;

/// <summary>A page of requests with the total hours of everything matching the filter.</summary>
public record OvertimePageDto(IReadOnlyList<OvertimeRequestDto> Items, int TotalCount, int PageNumber, int PageSize, decimal TotalHours);
