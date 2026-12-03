namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>A job posting with all its candidates.</summary>
public record JobDetailDto(JobDto Job, IReadOnlyList<CandidateDto> Candidates);
