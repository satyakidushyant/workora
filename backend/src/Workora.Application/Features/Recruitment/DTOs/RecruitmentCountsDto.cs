namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Headline numbers for the company.</summary>
public record RecruitmentCountsDto(int OpenJobs, int ActiveCandidates, int UpcomingInterviews, int OffersOut);
