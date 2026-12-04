namespace Workora.Application.Features.Training.DTOs;

/// <summary>A page of programs and the headline numbers.</summary>
public record TrainingProgramPageDto(IReadOnlyList<TrainingProgramDto> Items, int TotalCount, int PageNumber, int PageSize, TrainingCountsDto Counts);
