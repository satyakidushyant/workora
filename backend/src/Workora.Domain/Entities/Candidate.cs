using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A person in the hiring pipeline of one job posting; carries the posting's company.
/// Applied → Screening → Interview → Offered → Hired; Rejected or Withdrawn on the way out, from where
/// they can be brought back to screening. Owns their interview rounds, offers and timeline.
/// </summary>
public class Candidate : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// The company of the job posting.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>
    /// Foreign key identifier for the job posting.
    /// </summary>
    public int JobPostingId { get; private set; }

    /// <summary>
    /// Navigation property to the job posting.
    /// </summary>
    public JobPosting JobPosting { get; private set; } = null!;

    /// <summary>
    /// First name.
    /// </summary>
    public string FirstName { get; private set; } = null!;

    /// <summary>
    /// Last name.
    /// </summary>
    public string LastName { get; private set; } = null!;

    /// <summary>
    /// Email address; the offer link goes here.
    /// </summary>
    public EmailAddress Email { get; private set; } = null!;

    /// <summary>
    /// Phone number.
    /// </summary>
    public string? Phone { get; private set; }

    /// <summary>
    /// Where the candidate came from (referral, job board, ...).
    /// </summary>
    public string? Source { get; private set; }

    /// <summary>
    /// Link to the resume.
    /// </summary>
    public string? ResumeUrl { get; private set; }

    /// <summary>
    /// Current stage.
    /// </summary>
    public CandidateStage Stage { get; private set; } = CandidateStage.Applied;

    /// <summary>
    /// Why the candidate was rejected or withdrew.
    /// </summary>
    public string? RejectionReason { get; private set; }

    /// <summary>
    /// When the candidate was added.
    /// </summary>
    public DateTimeOffset AppliedDate { get; private set; }

    /// <summary>
    /// The employee record created on hiring.
    /// </summary>
    public int? EmployeeId { get; private set; }

    /// <summary>
    /// When the candidate was hired.
    /// </summary>
    public DateTimeOffset? HiredAt { get; private set; }

    private readonly List<Interview> _interviews = new();

    /// <summary>
    /// Interview rounds.
    /// </summary>
    public IReadOnlyCollection<Interview> Interviews => _interviews.AsReadOnly();

    private readonly List<JobOffer> _offers = new();

    /// <summary>
    /// Offers made, including withdrawn and declined ones.
    /// </summary>
    public IReadOnlyCollection<JobOffer> Offers => _offers.AsReadOnly();

    private readonly List<CandidateNote> _notes = new();

    /// <summary>
    /// Timeline: recruiters' notes and activity lines.
    /// </summary>
    public IReadOnlyCollection<CandidateNote> Notes => _notes.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Candidate() { }

    /// <summary>
    /// Still in the running (not hired, rejected or withdrawn).
    /// </summary>
    public bool IsInPipeline => Stage is CandidateStage.Applied or CandidateStage.Screening or CandidateStage.Interview or CandidateStage.Offered;

    /// <summary>
    /// The offer still in play (draft, sent or accepted), if any.
    /// </summary>
    public JobOffer? LiveOffer => _offers.FirstOrDefault(o => o.IsLive);

    /// <summary>
    /// Full name.
    /// </summary>
    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>
    /// Adds a candidate to a posting.
    /// </summary>
    public static Candidate Create(
        int companyId,
        int jobPostingId,
        string firstName,
        string lastName,
        EmailAddress email,
        string? phone,
        string? source,
        string? resumeUrl,
        DateTimeOffset appliedAt)
    {
        var candidate = new Candidate
        {
            CompanyId = companyId,
            JobPostingId = jobPostingId,
            Stage = CandidateStage.Applied,
            AppliedDate = appliedAt,
            IsActive = true
        };
        candidate.Set(firstName, lastName, email, phone, source, resumeUrl);
        return candidate;
    }

    /// <summary>
    /// Changes the contact details; not once hired.
    /// </summary>
    public void UpdateDetails(string firstName, string lastName, EmailAddress email, string? phone, string? source, string? resumeUrl)
    {
        if (Stage == CandidateStage.Hired) throw new DomainException(RecruitmentMessages.CandidateIsHired);
        Set(firstName, lastName, email, phone, source, resumeUrl);
    }

    /// <summary>
    /// Applied → Screening.
    /// </summary>
    public void Screen()
    {
        if (Stage != CandidateStage.Applied) throw new DomainException(string.Format(RecruitmentMessages.CandidateIsNotFormat, "new"));
        Stage = CandidateStage.Screening;
    }

    /// <summary>
    /// Applied or Screening → Interview.
    /// </summary>
    public void Shortlist()
    {
        if (Stage != CandidateStage.Applied && Stage != CandidateStage.Screening)
            throw new DomainException(string.Format(RecruitmentMessages.CandidateIsNotFormat, "new or in screening"));
        Stage = CandidateStage.Interview;
    }

    /// <summary>
    /// Rejects a candidate still in the pipeline; a draft or sent offer is withdrawn.
    /// </summary>
    public void Reject(string reason, DateTimeOffset at)
    {
        if (!IsInPipeline) throw new DomainException(string.Format(RecruitmentMessages.CandidateIsNotFormat, "in the pipeline"));
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException(RecruitmentMessages.ReasonIsRequired);
        if (LiveOffer is { Status: OfferStatus.Accepted }) throw new DomainException(RecruitmentMessages.CandidateHasAcceptedOffer);
        LiveOffer?.Withdraw(at);
        Stage = CandidateStage.Rejected;
        RejectionReason = reason.Trim();
    }

    /// <summary>
    /// The candidate withdrew; a draft or sent offer is withdrawn too.
    /// </summary>
    public void Withdraw(string? reason, DateTimeOffset at)
    {
        if (!IsInPipeline) throw new DomainException(string.Format(RecruitmentMessages.CandidateIsNotFormat, "in the pipeline"));
        if (LiveOffer is { Status: OfferStatus.Draft or OfferStatus.Sent } offer) offer.Withdraw(at);
        Stage = CandidateStage.Withdrawn;
        RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }

    /// <summary>
    /// Rejected or Withdrawn → Screening.
    /// </summary>
    public void Reconsider()
    {
        if (Stage != CandidateStage.Rejected && Stage != CandidateStage.Withdrawn)
            throw new DomainException(string.Format(RecruitmentMessages.CandidateIsNotFormat, "rejected or withdrawn"));
        Stage = CandidateStage.Screening;
        RejectionReason = null;
    }

    /// <summary>
    /// Schedules the next interview round; a new or screened candidate moves to interviews.
    /// </summary>
    public Interview ScheduleInterview(int interviewerEmployeeId, DateTimeOffset scheduledAt, string locationOrLink)
    {
        if (!IsInPipeline || Stage == CandidateStage.Offered)
            throw new DomainException(string.Format(RecruitmentMessages.CandidateIsNotFormat, "in interviews"));
        var round = _interviews.Count(i => i.Status != InterviewStatus.Cancelled) + 1;
        var interview = Interview.Create(Id, round, interviewerEmployeeId, scheduledAt, locationOrLink);
        if (TenantId != 0) interview.AssignTenant(TenantId);
        _interviews.Add(interview);
        if (Stage is CandidateStage.Applied or CandidateStage.Screening) Stage = CandidateStage.Interview;
        return interview;
    }

    /// <summary>
    /// Drafts an offer; only one offer can be in play at a time.
    /// </summary>
    public JobOffer DraftOffer(int designationId, decimal offeredSalary, DateOnly joiningDate, string? notes)
    {
        if (Stage != CandidateStage.Interview) throw new DomainException(RecruitmentMessages.CandidateNotReadyForOffer);
        if (LiveOffer != null) throw new DomainException(RecruitmentMessages.CandidateHasLiveOffer);
        var offer = JobOffer.Create(Id, designationId, offeredSalary, joiningDate, notes);
        if (TenantId != 0) offer.AssignTenant(TenantId);
        _offers.Add(offer);
        return offer;
    }

    /// <summary>
    /// Sends the draft offer with a fresh link, keeping what its letter says; the candidate moves to Offered.
    /// </summary>
    public void SendOffer(JobOffer offer, string tokenHash, DateTimeOffset linkExpiresAt, DateTimeOffset at, OfferLetterTerms letter)
    {
        offer.Send(tokenHash, linkExpiresAt, at, letter);
        Stage = CandidateStage.Offered;
    }

    /// <summary>
    /// Withdraws a draft or sent offer; an offered candidate goes back to interviews.
    /// </summary>
    public void WithdrawOffer(JobOffer offer, DateTimeOffset at)
    {
        offer.Withdraw(at);
        if (Stage == CandidateStage.Offered) Stage = CandidateStage.Interview;
    }

    /// <summary>
    /// The candidate declined the offer through their link and leaves the pipeline.
    /// </summary>
    public void DeclineOffer(JobOffer offer, string? reason, DateTimeOffset at)
    {
        offer.Decline(reason, at);
        Stage = CandidateStage.Withdrawn;
        RejectionReason = offer.DeclineReason;
    }

    /// <summary>
    /// Offered with an accepted offer → Hired, linked to the new employee record.
    /// </summary>
    public void Hire(int employeeId, DateTimeOffset at)
    {
        if (Stage != CandidateStage.Offered || LiveOffer is not { Status: OfferStatus.Accepted })
            throw new DomainException(RecruitmentMessages.NoAcceptedOffer);
        Stage = CandidateStage.Hired;
        EmployeeId = employeeId;
        HiredAt = at;
    }

    /// <summary>
    /// Adds a timeline entry.
    /// </summary>
    public CandidateNote AddNote(CandidateNoteKind kind, int? authorUserId, string authorName, string body)
    {
        var note = CandidateNote.Create(Id, kind, authorUserId, authorName, body);
        if (TenantId != 0) note.AssignTenant(TenantId);
        _notes.Add(note);
        return note;
    }

    private void Set(string firstName, string lastName, EmailAddress email, string? phone, string? source, string? resumeUrl)
    {
        if (string.IsNullOrWhiteSpace(firstName)) throw new DomainException(RecruitmentMessages.FirstNameIsRequired);
        if (string.IsNullOrWhiteSpace(lastName)) throw new DomainException(RecruitmentMessages.LastNameIsRequired);
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email;
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        Source = string.IsNullOrWhiteSpace(source) ? null : source.Trim();
        ResumeUrl = string.IsNullOrWhiteSpace(resumeUrl) ? null : resumeUrl.Trim();
    }
}
