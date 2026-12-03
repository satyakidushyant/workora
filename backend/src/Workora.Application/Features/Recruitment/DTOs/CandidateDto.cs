using Workora.Application.Features.Recruitment.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>A candidate in a list or on the board.</summary>
public record CandidateDto(
    int Id,
    int JobPostingId,
    string JobTitle,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string? Phone,
    string? Source,
    string? ResumeUrl,
    CandidateStage Stage,
    string? RejectionReason,
    DateTimeOffset AppliedAt,
    int? EmployeeId,
    DateTimeOffset? HiredAt,
    DateTimeOffset? NextInterviewAt,
    OfferStatus? OfferStatus,
    CandidateActionsDto Actions)
{
    /// <summary>Maps a candidate loaded with posting, interviews and offers.</summary>
    public static CandidateDto From(Candidate c, RecruitmentActor actor, DateTimeOffset now)
    {
        var next = c.Interviews.Where(i => i.Status == InterviewStatus.Scheduled && actor.CanSee(i))
            .OrderBy(i => i.ScheduledAt).Select(i => (DateTimeOffset?)i.ScheduledAt).FirstOrDefault();
        var offer = actor.SeesOffers ? c.Offers.OrderByDescending(o => o.Id).FirstOrDefault()?.StatusAt(now) : null;
        return new(c.Id, c.JobPostingId, c.JobPosting?.Title ?? string.Empty, c.FirstName, c.LastName, c.FullName, c.Email.Value,
            c.Phone, c.Source, c.ResumeUrl, c.Stage, c.RejectionReason, c.AppliedDate, c.EmployeeId, c.HiredAt, next, offer, actor.Actions(c));
    }
}
