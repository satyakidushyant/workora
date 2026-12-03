namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>A page of tasks with counts.</summary>
public record TaskPageDto(IReadOnlyList<TaskDto> Items, int TotalCount, int PageNumber, int PageSize, TaskCountsDto Counts);
