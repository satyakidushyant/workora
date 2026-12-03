namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>A page of candidates.</summary>
public record CandidatePageDto(IReadOnlyList<CandidateDto> Items, int TotalCount, int PageNumber, int PageSize);
