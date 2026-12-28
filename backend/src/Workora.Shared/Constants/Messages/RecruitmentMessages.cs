namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages of the recruitment module.</summary>
public static class RecruitmentMessages
{
    // Job postings
    public const string JobPostingCreated = "Job posting created.";
    public const string JobPostingUpdated = "Job posting updated.";
    public const string JobPostingPublished = "Job posting is open for candidates.";
    public const string JobPostingOnHold = "Job posting is on hold.";
    public const string JobPostingClosed = "Job posting closed.";
    public const string JobPostingReopened = "Job posting reopened.";
    public const string JobPostingNotFound = "Job posting not found.";
    public const string JobIsClosed = "The job posting is closed.";
    public const string JobIsNotFormat = "The job posting is not {0}.";
    public const string JobNotTakingCandidates = "Candidates can only be added to an open job posting.";
    public const string ChooseDepartmentOfThisCompany = "Choose a department of this company.";
    public const string JobTitleIsRequired = "Job title is required.";
    public const string JobDescriptionIsRequired = "Job description is required.";
    public const string RequirementsAreRequired = "Requirements are required.";
    public const string LocationIsRequired = "Location is required.";
    public const string ValidDepartmentIDIsRequired = "Choose a department.";
    public const string ExperienceCannotBeNegative = "Experience cannot be negative.";
    public const string MaxExperienceCannotBeLessThan = "Maximum experience cannot be less than the minimum.";
    public const string SalaryCannotBeNegative = "Salary cannot be negative.";
    public const string MaxSalaryCannotBeLessThan = "Maximum salary cannot be less than the minimum.";
    public const string OpeningsMustBeAtLeastOne = "There must be at least one opening.";
    public const string OpeningsTooMany = "There can be at most 500 openings.";

    // Candidates
    public const string CandidateAdded = "Candidate added.";
    public const string CandidateUpdated = "Candidate updated.";
    public const string CandidateMoved = "Candidate moved.";
    public const string CandidateRejected = "Candidate rejected.";
    public const string CandidateWithdrawn = "Candidate withdrawn.";
    public const string CandidateNotFound = "Candidate not found.";
    public const string CandidateAlreadyApplied = "This email has already applied for this job.";
    public const string CandidateIsNotFormat = "The candidate is not {0}.";
    public const string CandidateIsHired = "The candidate has already been hired.";
    public const string CandidateHasAcceptedOffer = "The candidate has accepted an offer; withdraw them instead.";
    public const string NoteAdded = "Note added.";
    public const string ActionNotAllowed = "You cannot do this on this candidate.";
    public const string FirstNameIsRequired = "First name is required.";
    public const string LastNameIsRequired = "Last name is required.";
    public const string ValidEmailIsRequired = "A valid email is required.";
    public const string ValidJobPostingIDIsRequired = "Choose a job posting.";
    public const string ReasonIsRequired = "Give a reason.";
    public const string NoteIsRequired = "Write a note.";
    public const string TextTooLong = "The text is too long.";
    public const string ResumeLinkInvalid = "The resume link must start with http:// or https://.";

    // Interviews
    public const string InterviewScheduled = "Interview scheduled.";
    public const string InterviewRescheduled = "Interview rescheduled.";
    public const string InterviewCancelled = "Interview cancelled.";
    public const string InterviewFeedbackSubmitted = "Feedback submitted.";
    public const string InterviewNotFound = "Interview not found.";
    public const string InterviewIsNotScheduled = "The interview is no longer scheduled.";
    public const string ChooseInterviewerOfThisCompany = "Choose an interviewer of this company.";
    public const string InterviewerHasLeft = "This employee has left the company.";
    public const string ValidInterviewerIDIsRequired = "Choose an interviewer.";
    public const string LocationOrMeetingLinkIsRequired = "Location or meeting link is required.";
    public const string ScheduledTimeIsRequired = "Choose when the interview is.";
    public const string ScheduledTimeTooFarBack = "The interview cannot be more than a week in the past.";
    public const string FeedbackCommentsAreRequired = "Feedback is required.";
    public const string RatingMustBeBetween1And = "Rating must be between 1 and 5.";
    public const string ResultIsRequired = "Choose a result.";

    // Offers
    public const string OfferCreated = "Offer drafted.";
    public const string OfferUpdated = "Offer updated.";
    public const string OfferSent = "Offer sent to the candidate.";
    public const string OfferResent = "A new offer link was sent to the candidate.";
    public const string OfferWithdrawn = "Offer withdrawn.";
    public const string OfferNotFound = "Offer not found.";
    public const string OfferIsNotFormat = "The offer is not {0}.";
    public const string CandidateHasLiveOffer = "The candidate already has an offer in progress.";
    public const string CandidateNotReadyForOffer = "Interview the candidate before making an offer.";
    public const string ChooseDesignation = "Choose a designation.";
    public const string OfferedSalaryMustBeGreaterThan = "Offered salary must be greater than zero.";
    public const string JoiningDateCannotBeInPast = "The joining date cannot be in the past.";
    public const string CandidateHired = "Candidate hired; their employee record is ready.";
    public const string NoAcceptedOffer = "The candidate has not accepted an offer.";
    public const string DateOfBirthIsRequired = "Date of birth is required.";

    // Offer letter (the candidate's link)
    public const string OfferLinkInvalid = "This offer link is not valid. Ask the company to send it again.";
    public const string OfferLinkExpired = "This offer link has expired. Ask the company to send it again.";
    public const string OfferLetterLinkExpired = "This link has expired. Ask the company for a copy of your offer letter.";
    public const string OfferLetterWithdrawn = "This offer has been withdrawn, so its letter is no longer available.";
    public const string OfferAccepted = "Thank you. You have accepted the offer.";
    public const string OfferDeclined = "You have declined the offer.";
    public const string OfferAlreadyAnswered = "This offer has already been answered.";
    public const string TokenIsRequired = "The offer link is incomplete.";

    // Activity lines on the candidate's timeline
    public const string AddedCandidateFormat = "Added the candidate for {0}";
    public const string MovedToScreening = "Moved them to screening";
    public const string Shortlisted = "Shortlisted them for interviews";
    public const string RejectedFormat = "Rejected them: {0}";
    public const string WithdrawnFormat = "Marked them as withdrawn: {0}";
    public const string Withdrawn = "Marked them as withdrawn";
    public const string Reconsidered = "Brought them back for screening";
    public const string ScheduledRoundFormat = "Scheduled round {0} with {1}";
    public const string RescheduledRoundFormat = "Rescheduled round {0}";
    public const string CancelledRoundFormat = "Cancelled round {0}";
    public const string FeedbackRoundFormat = "Round {0} feedback: {1}";
    public const string DraftedOffer = "Drafted an offer";
    public const string SentOffer = "Sent the offer";
    public const string ResentOffer = "Sent a new offer link";
    public const string WithdrewOffer = "Withdrew the offer";
    public const string AcceptedOffer = "Accepted the offer";
    public const string DeclinedOfferFormat = "Declined the offer: {0}";
    public const string DeclinedOffer = "Declined the offer";
    public const string HiredAsFormat = "Hired them as {0}";
}
