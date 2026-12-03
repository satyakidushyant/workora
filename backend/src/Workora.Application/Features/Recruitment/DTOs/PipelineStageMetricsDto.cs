using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>
/// Recruitment pipeline stage summary DTO.
/// </summary>
public record PipelineStageMetricsDto(
    CandidateStage Stage,
    int Count);
