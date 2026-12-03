namespace Workora.Application.Features.Performance.DTOs;

/// <summary>A cycle with every review in it.</summary>
public record CycleDetailDto(CycleDto Cycle, IReadOnlyList<AppraisalDto> Appraisals);
