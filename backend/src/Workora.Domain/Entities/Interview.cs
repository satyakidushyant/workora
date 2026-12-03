using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// One interview round of a candidate with one interviewer.
/// Scheduled → Completed (the interviewer's feedback) or Cancelled.
/// </summary>
public class Interview : TenantAuditableEntity
{
    /// <summary>
    /// Foreign key identifier for the candidate.
    /// </summary>
    public int CandidateId { get; private set; }

    /// <summary>
    /// Navigation property to the candidate.
    /// </summary>
    public Candidate Candidate { get; private set; } = null!;

    /// <summary>
    /// Round number, starting at 1 (cancelled rounds do not count).
    /// </summary>
    public int Round { get; private set; } = 1;

    /// <summary>
    /// Foreign key identifier for the employee conducting the interview.
    /// </summary>
    public int InterviewerEmployeeId { get; private set; }

    /// <summary>
    /// Navigation property to the interviewer.
    /// </summary>
    public Employee Interviewer { get; private set; } = null!;

    /// <summary>
    /// When the interview is.
    /// </summary>
    public DateTimeOffset ScheduledAt { get; private set; }

    /// <summary>
    /// Room, address or video call link.
    /// </summary>
    public string LocationOrLink { get; private set; } = null!;

    /// <summary>
    /// Status of the round.
    /// </summary>
    public InterviewStatus Status { get; private set; } = InterviewStatus.Scheduled;

    /// <summary>
    /// The interviewer's verdict.
    /// </summary>
    public InterviewResult? Result { get; private set; }

    /// <summary>
    /// The interviewer's written feedback.
    /// </summary>
    public string? Feedback { get; private set; }

    /// <summary>
    /// Rating from 1 to 5.
    /// </summary>
    public int? Rating { get; private set; }

    /// <summary>
    /// When the feedback was submitted.
    /// </summary>
    public DateTimeOffset? ConductedAt { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Interview() { }

    /// <summary>
    /// Creates a scheduled round; use <see cref="Entities.Candidate.ScheduleInterview"/>.
    /// </summary>
    internal static Interview Create(int candidateId, int round, int interviewerEmployeeId, DateTimeOffset scheduledAt, string locationOrLink)
    {
        if (string.IsNullOrWhiteSpace(locationOrLink)) throw new DomainException(RecruitmentMessages.LocationOrMeetingLinkIsRequired);
        return new Interview
        {
            CandidateId = candidateId,
            Round = round,
            InterviewerEmployeeId = interviewerEmployeeId,
            ScheduledAt = scheduledAt.ToUniversalTime(),
            LocationOrLink = locationOrLink.Trim(),
            Status = InterviewStatus.Scheduled,
            IsActive = true
        };
    }

    /// <summary>
    /// Moves a scheduled round to another time, place or interviewer.
    /// </summary>
    public void Reschedule(int interviewerEmployeeId, DateTimeOffset scheduledAt, string locationOrLink)
    {
        EnsureScheduled();
        if (string.IsNullOrWhiteSpace(locationOrLink)) throw new DomainException(RecruitmentMessages.LocationOrMeetingLinkIsRequired);
        InterviewerEmployeeId = interviewerEmployeeId;
        ScheduledAt = scheduledAt.ToUniversalTime();
        LocationOrLink = locationOrLink.Trim();
    }

    /// <summary>
    /// Cancels a scheduled round.
    /// </summary>
    public void Cancel()
    {
        EnsureScheduled();
        Status = InterviewStatus.Cancelled;
    }

    /// <summary>
    /// Records the interviewer's verdict, rating (1-5) and feedback.
    /// </summary>
    public void SubmitFeedback(InterviewResult result, int rating, string feedback, DateTimeOffset at)
    {
        EnsureScheduled();
        if (rating is < 1 or > 5) throw new DomainException(RecruitmentMessages.RatingMustBeBetween1And);
        if (string.IsNullOrWhiteSpace(feedback)) throw new DomainException(RecruitmentMessages.FeedbackCommentsAreRequired);
        Result = result;
        Rating = rating;
        Feedback = feedback.Trim();
        Status = InterviewStatus.Completed;
        ConductedAt = at.ToUniversalTime();
    }

    private void EnsureScheduled()
    {
        if (Status != InterviewStatus.Scheduled) throw new DomainException(RecruitmentMessages.InterviewIsNotScheduled);
    }
}
