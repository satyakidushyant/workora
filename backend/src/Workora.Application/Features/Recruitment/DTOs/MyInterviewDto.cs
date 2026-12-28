using Workora.Application.Features.Recruitment.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>A round given to the caller, with who and what it is for.</summary>
public record MyInterviewDto(InterviewDto Interview, Guid CandidateId, string CandidateName, string JobTitle, CandidateStage Stage, string? ResumeUrl)
{
    /// <summary>Maps a round loaded with candidate, posting and interviewer.</summary>
    public static MyInterviewDto From(Interview i, RecruitmentActor actor) => new(
        InterviewDto.From(i, actor), i.Candidate.Uuid, i.Candidate.FullName, i.Candidate.JobPosting?.Title ?? string.Empty, i.Candidate.Stage, i.Candidate.ResumeUrl);
}
