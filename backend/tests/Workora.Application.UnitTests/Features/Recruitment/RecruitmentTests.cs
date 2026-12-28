using FluentAssertions;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Application.Features.Recruitment.Common;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Recruitment.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.Recruitment;

public class RecruitmentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    // HR (employee 3) runs recruitment; employee 4 interviews; employee 5 has nothing to do with it.
    private static RecruitmentActor Hr => new(3, 30, "Hana K", true, true, true, true);
    private static RecruitmentActor Recruiter => new(6, 60, "Rita K", true, false, true, false);
    private static RecruitmentActor Interviewer => new(4, 40, "Ravi K", false, false, false, false);
    private static RecruitmentActor Stranger => new(5, 50, "Mona K", false, false, false, false);

    private static JobPosting Job() =>
        JobPosting.Create(1, 2, " Backend developer ", "Build APIs", ".NET, SQL", EmploymentType.FullTime, " Pune ", 2, 5, 800000, 1400000, 2, null);

    private static readonly OfferLetterTerms Terms = new("Acme", "Asha Rao", "Backend developer", "Engineering", "Engineer", "Pune", EmploymentType.FullTime, "INR");

    private static Candidate Applied() =>
        Candidate.Create(1, 1, " Asha ", " Rao ", EmailAddress.Create("asha@example.com"), "98765", "Referral", null, Now);

    [Fact]
    public void Posting_opens_pauses_closes_and_reopens()
    {
        var j = Job();
        j.Title.Should().Be("Backend developer");
        j.Location.Should().Be("Pune");
        j.Status.Should().Be(JobStatus.Draft);
        Hr.Actions(j).Should().Match<JobActionsDto>(a => a.Publish && a.Edit && a.Close && !a.Hold && !a.Reopen && !a.AddCandidate);

        j.Publish();
        j.IsOpen.Should().BeTrue();
        Hr.Actions(j).Should().Match<JobActionsDto>(a => a.Hold && a.AddCandidate && !a.Publish);
        Recruiter.Actions(j).Should().Match<JobActionsDto>(a => a.AddCandidate && !a.Edit && !a.Close, "managing candidates is not managing postings");

        j.Hold();
        Hr.Actions(j).AddCandidate.Should().BeFalse("a paused posting takes no new candidates");
        j.Publish();
        j.Close();
        Hr.Actions(j).Should().Match<JobActionsDto>(a => a.Reopen && !a.Edit && !a.Close);
        j.Invoking(x => x.Update(2, "t", "d", "r", EmploymentType.FullTime, "l", 0, 1, null, null, 1, null)).Should().Throw<DomainException>();
        j.Reopen();
        j.Status.Should().Be(JobStatus.Published);
    }

    [Fact]
    public void Posting_rejects_bad_ranges()
    {
        var create = (int min, int max, decimal? smin, decimal? smax, int openings) => () =>
            JobPosting.Create(1, 2, "T", "D", "R", EmploymentType.FullTime, "L", min, max, smin, smax, openings, null);
        create(5, 2, null, null, 1).Should().Throw<DomainException>();
        create(0, 2, 10, 5, 1).Should().Throw<DomainException>();
        create(0, 2, null, null, 0).Should().Throw<DomainException>();
        create(0, 0, null, 5, 1).Should().NotThrow();
    }

    [Fact]
    public void Candidate_moves_through_screening_and_interviews()
    {
        var c = Applied();
        c.FirstName.Should().Be("Asha");
        c.FullName.Should().Be("Asha Rao");
        Hr.Actions(c).Should().Match<CandidateActionsDto>(a => a.Screen && a.Shortlist && a.Reject && a.Schedule && !a.Offer && !a.Hire);

        c.Screen();
        c.Stage.Should().Be(CandidateStage.Screening);
        c.Invoking(x => x.Screen()).Should().Throw<DomainException>();

        var first = c.ScheduleInterview(4, Now.AddDays(1), " Room 2 ");
        c.Stage.Should().Be(CandidateStage.Interview, "scheduling a round shortlists the candidate");
        first.Round.Should().Be(1);
        first.LocationOrLink.Should().Be("Room 2");
        first.Cancel();
        c.ScheduleInterview(4, Now.AddDays(2), "Room 2").Round.Should().Be(1, "cancelled rounds do not count");
        c.ScheduleInterview(7, Now.AddDays(3), "Video").Round.Should().Be(2);
    }

    [Fact]
    public void Interviewer_sees_only_their_rounds_and_gives_feedback_once()
    {
        var c = Applied();
        var mine = c.ScheduleInterview(4, Now.AddDays(1), "Room 2");
        var other = c.ScheduleInterview(7, Now.AddDays(2), "Room 3");

        Interviewer.CanSee(c).Should().BeTrue();
        Stranger.CanSee(c).Should().BeFalse();
        Interviewer.CanSee(mine).Should().BeTrue();
        Interviewer.CanSee(other).Should().BeFalse();
        Interviewer.Actions(mine).Should().Match<InterviewActionsDto>(a => a.Feedback && !a.Cancel && !a.Reschedule);
        Hr.Actions(mine).Should().Match<InterviewActionsDto>(a => a.Cancel && a.Reschedule && !a.Feedback, "only the interviewer gives feedback");
        Interviewer.Actions(c).Should().Match<CandidateActionsDto>(a => !a.Reject && !a.Note && !a.Offer);

        mine.Invoking(x => x.SubmitFeedback(InterviewResult.Passed, 6, "Good", Now)).Should().Throw<DomainException>();
        mine.SubmitFeedback(InterviewResult.Passed, 4, " Strong on SQL ", Now);
        mine.Status.Should().Be(InterviewStatus.Completed);
        mine.Feedback.Should().Be("Strong on SQL");
        Interviewer.Actions(mine).Feedback.Should().BeFalse();
        mine.Invoking(x => x.Cancel()).Should().Throw<DomainException>();

        var detail = CandidateDetailDto.From(c, null, Interviewer, Now);
        detail.Interviews.Should().ContainSingle(i => i.Id == mine.Uuid);
        detail.Offers.Should().BeEmpty();
        detail.Notes.Should().BeEmpty();
    }

    [Fact]
    public void Offer_is_sent_accepted_and_the_candidate_hired()
    {
        var c = Applied();
        c.Invoking(x => x.DraftOffer(9, 1200000, new DateOnly(2027, 1, 4), null)).Should().Throw<DomainException>("interview them first");
        c.Shortlist();
        Hr.Actions(c).Offer.Should().BeTrue();
        Recruiter.Actions(c).Offer.Should().BeFalse("making offers needs recruitment.offer");

        var offer = c.DraftOffer(9, 1200000, new DateOnly(2027, 1, 4), " Joining bonus 50k ");
        offer.Status.Should().Be(OfferStatus.Draft);
        offer.Notes.Should().Be("Joining bonus 50k");
        c.Invoking(x => x.DraftOffer(9, 1, new DateOnly(2027, 1, 4), null)).Should().Throw<DomainException>("one offer at a time");
        Hr.Actions(offer).Should().Match<OfferActionsDto>(a => a.Edit && a.Send && a.Withdraw && !a.Resend);
        offer.Invoking(o => o.Accept(Now)).Should().Throw<DomainException>("a draft cannot be answered");

        c.SendOffer(offer, "hash-1", Now.AddDays(7), Now, Terms);
        c.Stage.Should().Be(CandidateStage.Offered);
        offer.CanRespondAt(Now.AddDays(6)).Should().BeTrue();
        offer.StatusAt(Now.AddDays(8)).Should().Be(OfferStatus.Expired);
        Hr.Actions(offer).Should().Match<OfferActionsDto>(a => a.Resend && a.Withdraw && !a.Edit && !a.Send);
        offer.Invoking(o => o.Update(9, 1, new DateOnly(2027, 1, 4), null)).Should().Throw<DomainException>();

        offer.Resend("hash-2", Now.AddDays(10), Now.AddDays(3));
        offer.TokenHash.Should().Be("hash-2");
        offer.Accept(Now.AddDays(9));
        offer.Status.Should().Be(OfferStatus.Accepted);
        offer.Invoking(o => o.Accept(Now.AddDays(9))).Should().Throw<DomainException>();
        Hr.Actions(c).Should().Match<CandidateActionsDto>(a => a.Hire && a.Withdraw && !a.Reject, "an accepted candidate is withdrawn, not rejected");

        c.Hire(77, Now.AddDays(10));
        c.Stage.Should().Be(CandidateStage.Hired);
        c.EmployeeId.Should().Be(77);
        Hr.Actions(c).Should().Match<CandidateActionsDto>(a => !a.Hire && !a.Edit && !a.Withdraw);
    }

    [Fact]
    public void Expired_link_cannot_be_used_and_decline_ends_the_candidacy()
    {
        var c = Applied();
        c.Shortlist();
        var offer = c.DraftOffer(9, 900000, new DateOnly(2027, 2, 1), null);
        c.SendOffer(offer, "hash", Now.AddDays(7), Now, Terms);
        offer.Invoking(o => o.Accept(Now.AddDays(8))).Should().Throw<DomainException>();

        c.DeclineOffer(offer, " Took another offer ", Now.AddDays(2));
        offer.Status.Should().Be(OfferStatus.Declined);
        c.Stage.Should().Be(CandidateStage.Withdrawn);
        c.RejectionReason.Should().Be("Took another offer");
        c.LiveOffer.Should().BeNull();
    }

    [Fact]
    public void Rejecting_withdraws_a_sent_offer_and_reconsider_brings_them_back()
    {
        var c = Applied();
        c.Shortlist();
        var offer = c.DraftOffer(9, 900000, new DateOnly(2027, 2, 1), null);
        c.SendOffer(offer, "hash", Now.AddDays(7), Now, Terms);
        c.Invoking(x => x.Reject(" ", Now)).Should().Throw<DomainException>();

        c.Reject("Salary expectations", Now);
        offer.Status.Should().Be(OfferStatus.Withdrawn);
        offer.TokenHash.Should().BeNull("the link stops working");
        c.Stage.Should().Be(CandidateStage.Rejected);

        c.Reconsider();
        c.Stage.Should().Be(CandidateStage.Screening);
        c.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void Withdrawing_an_offer_puts_the_candidate_back_in_interviews()
    {
        var c = Applied();
        c.Shortlist();
        var offer = c.DraftOffer(9, 900000, new DateOnly(2027, 2, 1), null);
        c.SendOffer(offer, "hash", Now.AddDays(7), Now, Terms);
        c.WithdrawOffer(offer, Now);
        c.Stage.Should().Be(CandidateStage.Interview);
        Hr.Actions(c).Offer.Should().BeTrue("a new offer can be made");
    }

    [Fact]
    public void Validators_need_a_reject_reason_and_a_web_resume_link()
    {
        new MoveCandidateCommandValidator().Validate(new MoveCandidateCommand(FakeEntityIdResolver.Uuid(1), CandidateMove.Reject, " ")).IsValid.Should().BeFalse();
        new MoveCandidateCommandValidator().Validate(new MoveCandidateCommand(FakeEntityIdResolver.Uuid(1), CandidateMove.Withdraw, null)).IsValid.Should().BeTrue();
        new AddCandidateCommandValidator().Validate(new AddCandidateCommand(FakeEntityIdResolver.Uuid(1), "A", "R", "a@x.com", null, null, "javascript:alert(1)")).IsValid.Should().BeFalse();
        new AddCandidateCommandValidator().Validate(new AddCandidateCommand(FakeEntityIdResolver.Uuid(1), "A", "R", "a@x.com", null, null, "https://cv.example.com/a")).IsValid.Should().BeTrue();
        new SubmitInterviewFeedbackCommandValidator().Validate(new SubmitInterviewFeedbackCommand(FakeEntityIdResolver.Uuid(1), InterviewResult.Passed, 0, "x")).IsValid.Should().BeFalse();
    }
}
