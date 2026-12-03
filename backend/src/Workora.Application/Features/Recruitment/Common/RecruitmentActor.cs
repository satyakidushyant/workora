using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.Common;

/// <summary>The signed-in user as far as recruitment goes.</summary>
/// <param name="EmployeeId">Their employee record, if any (interviewers are employees).</param>
/// <param name="UserId">Their numeric user id.</param>
/// <param name="Name">Their name, for the timeline.</param>
/// <param name="CanView">Holds recruitment.view: sees postings and candidates.</param>
/// <param name="CanEditJobs">Holds recruitment.create: writes, opens, pauses and closes postings.</param>
/// <param name="CanManage">Holds recruitment.manage: adds and moves candidates, schedules interviews, writes notes.</param>
/// <param name="CanOffer">Holds recruitment.offer: makes offers and hires.</param>
public record RecruitmentActor(int? EmployeeId, int UserId, string Name, bool CanView, bool CanEditJobs, bool CanManage, bool CanOffer)
{
    /// <summary>Sees the whole pipeline of the company.</summary>
    public bool SeesPipeline => CanView || CanEditJobs || CanManage || CanOffer;

    /// <summary>Sees offers and their pay.</summary>
    public bool SeesOffers => CanOffer || CanManage;

    /// <summary>Interviews this candidate in a round that is not cancelled.</summary>
    public bool IsInterviewerOf(Candidate c) =>
        EmployeeId.HasValue && c.Interviews.Any(i => i.InterviewerEmployeeId == EmployeeId && i.Status != InterviewStatus.Cancelled);

    /// <summary>May open the candidate: the pipeline, or just the candidate they interview.</summary>
    public bool CanSee(Candidate c) => SeesPipeline || IsInterviewerOf(c);

    /// <summary>May see this round (interviewers see only their own rounds).</summary>
    public bool CanSee(Interview i) => SeesPipeline || (EmployeeId.HasValue && i.InterviewerEmployeeId == EmployeeId);

    /// <summary>Allowed changes to a posting.</summary>
    public JobActionsDto Actions(JobPosting j) => new(
        Edit: CanEditJobs && j.Status != JobStatus.Closed,
        Publish: CanEditJobs && (j.Status == JobStatus.Draft || j.Status == JobStatus.OnHold),
        Hold: CanEditJobs && j.Status == JobStatus.Published,
        Close: CanEditJobs && j.Status != JobStatus.Closed,
        Reopen: CanEditJobs && j.Status == JobStatus.Closed,
        AddCandidate: CanManage && j.IsOpen);

    /// <summary>Allowed moves on a candidate (the posting must be loaded).</summary>
    public CandidateActionsDto Actions(Candidate c)
    {
        var live = c.LiveOffer;
        var reconsider = c.Stage is CandidateStage.Rejected or CandidateStage.Withdrawn
            && c.JobPosting is { } job && job.Status != JobStatus.Closed;
        return new CandidateActionsDto(
            Edit: CanManage && c.Stage != CandidateStage.Hired,
            Screen: CanManage && c.Stage == CandidateStage.Applied,
            Shortlist: CanManage && c.Stage is CandidateStage.Applied or CandidateStage.Screening,
            Reject: CanManage && c.IsInPipeline && live?.Status != OfferStatus.Accepted,
            Withdraw: CanManage && c.IsInPipeline,
            Reconsider: CanManage && reconsider,
            Schedule: CanManage && c.Stage is CandidateStage.Applied or CandidateStage.Screening or CandidateStage.Interview,
            Note: CanManage,
            Offer: CanOffer && c.Stage == CandidateStage.Interview && live == null,
            Hire: CanOffer && c.Stage == CandidateStage.Offered && live?.Status == OfferStatus.Accepted);
    }

    /// <summary>Allowed changes to an interview round.</summary>
    public InterviewActionsDto Actions(Interview i)
    {
        var scheduled = i.Status == InterviewStatus.Scheduled;
        return new InterviewActionsDto(
            Reschedule: CanManage && scheduled,
            Cancel: CanManage && scheduled,
            Feedback: scheduled && EmployeeId.HasValue && i.InterviewerEmployeeId == EmployeeId);
    }

    /// <summary>Allowed changes to an offer.</summary>
    public OfferActionsDto Actions(JobOffer o) => new(
        Edit: CanOffer && o.Status == OfferStatus.Draft,
        Send: CanOffer && o.Status == OfferStatus.Draft,
        Resend: CanOffer && o.Status == OfferStatus.Sent,
        Withdraw: CanOffer && (o.Status == OfferStatus.Draft || o.Status == OfferStatus.Sent));
}
