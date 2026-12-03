namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>A page of job postings with the company's headline numbers.</summary>
public record JobPageDto(IReadOnlyList<JobDto> Items, int TotalCount, int PageNumber, int PageSize, RecruitmentCountsDto Counts);
