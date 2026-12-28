using FluentAssertions;
using Workora.Application.Features.Performance.Commands;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Performance.DTOs;
using Workora.Application.Features.Performance.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Application.UnitTests.Features.Performance;

public class PerformanceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    // Employee 2 is reviewed by manager 1; HR is employee 3; employee 4 is unrelated.
    private static PerformanceActor Employee => new(2, "Asha K", false, false);
    private static PerformanceActor Manager => new(1, "Mona K", false, true);
    private static PerformanceActor Hr => new(3, "Hana K", true, true);
    private static PerformanceActor Stranger => new(4, "Ravi K", false, true);

    private static Appraisal Review() => Appraisal.Create(1, 7, 2, 1);

    [Fact]
    public void Cycle_dates_must_make_sense()
    {
        var c = PerformanceCycle.Create(1, " H2 2026 ", new(2026, 7, 1), new(2026, 12, 31), new(2027, 1, 15));
        c.Name.Should().Be("H2 2026");
        c.IsOpen.Should().BeTrue();
        FluentActions.Invoking(() => PerformanceCycle.Create(1, "X", new(2026, 7, 1), new(2026, 6, 30), new(2026, 7, 1))).Should().Throw<DomainException>();
        FluentActions.Invoking(() => PerformanceCycle.Create(1, "X", new(2026, 7, 1), new(2026, 7, 31), new(2026, 6, 1))).Should().Throw<DomainException>();
        c.Close(Now);
        c.Invoking(x => x.Edit("Y", new(2026, 7, 1), new(2026, 12, 31), new(2027, 1, 15))).Should().Throw<DomainException>();
    }

    [Fact]
    public void Review_goes_self_then_manager_then_hr()
    {
        var a = Review();
        Employee.Actions(a).Should().Match<AppraisalActionsDto>(x => x.SelfReview && !x.ManagerReview && !x.Finalize);
        Manager.Actions(a).ManagerReview.Should().BeFalse("the self review comes first");
        Hr.Actions(a).Should().Match<AppraisalActionsDto>(x => x.SkipSelfReview && x.Remove && x.ChangeReviewer);

        a.SubmitSelfReview(4, " Shipped the billing revamp ", Now);
        a.Status.Should().Be(AppraisalStatus.PendingManagerReview);
        a.SelfReviewComments.Should().Be("Shipped the billing revamp");
        Manager.Actions(a).ManagerReview.Should().BeTrue();
        Stranger.CanSee(a).Should().BeFalse();

        a.SubmitManagerReview(3, "Solid year", "Mona K", Now);
        a.Status.Should().Be(AppraisalStatus.ReadyToFinalize);
        Hr.Actions(a).Should().Match<AppraisalActionsDto>(x => x.Finalize && x.ReturnToManager && !x.ChangeReviewer);

        a.Finalize(4, null, "Hana K", Now);
        a.Status.Should().Be(AppraisalStatus.Finalized);
        a.FinalRating.Should().Be(4);
        Hr.Actions(a).Remove.Should().BeFalse();
    }

    [Fact]
    public void Employee_sees_manager_review_only_once_final()
    {
        var a = Review();
        a.SubmitSelfReview(4, "Good", Now);
        a.SubmitManagerReview(2, "Needs focus", "Mona K", Now);
        var mine = AppraisalDto.From(a, Employee);
        mine.ManagerRating.Should().BeNull();
        mine.ManagerComments.Should().BeNull();
        AppraisalDto.From(a, Manager).ManagerRating.Should().Be(2);

        a.Finalize(3, "Agreed at 3", "Hana K", Now);
        var after = AppraisalDto.From(a, Employee);
        after.ManagerRating.Should().Be(2);
        after.FinalRating.Should().Be(3);
        after.FinalComments.Should().Be("Agreed at 3");
    }

    [Fact]
    public void Nobody_reviews_or_signs_off_their_own_review()
    {
        var own = Appraisal.Create(1, 7, 3, 1); // HR's own review
        own.SubmitSelfReview(5, "Great", Now);
        Hr.Actions(own).ManagerReview.Should().BeFalse();
        own.SubmitManagerReview(4, "Good", "Mona K", Now);
        Hr.Actions(own).Finalize.Should().BeFalse();
        AppraisalDto.From(own, Hr).ManagerRating.Should().BeNull("HR is the employee here");
        Appraisal.Create(1, 7, 2, 2).ReviewerEmployeeId.Should().BeNull("an employee is never their own reviewer");
    }

    [Fact]
    public void Steps_out_of_order_are_refused()
    {
        var a = Review();
        a.Invoking(x => x.SubmitManagerReview(3, "x", "M", Now)).Should().Throw<DomainException>();
        a.Invoking(x => x.SubmitSelfReview(6, "x", Now)).Should().Throw<DomainException>();
        a.Invoking(x => x.SubmitSelfReview(3, " ", Now)).Should().Throw<DomainException>();
        a.SkipSelfReview();
        a.SelfReviewSkipped.Should().BeTrue();
        a.Status.Should().Be(AppraisalStatus.PendingManagerReview);
        a.SubmitManagerReview(3, "ok", "Mona K", Now);
        a.Invoking(x => x.ChangeReviewer(5)).Should().Throw<DomainException>();
        a.ReturnToManager();
        a.Status.Should().Be(AppraisalStatus.PendingManagerReview);
    }

    [Fact]
    public void Goal_progress_completes_and_reopens()
    {
        var g = Goal.Create(1, 2, " Learn Go ", "", new DateOnly(2027, 3, 31), "Asha K");
        g.Title.Should().Be("Learn Go");
        g.Description.Should().BeNull();
        g.UpdateProgress(100, "Done the course", Now);
        g.Status.Should().Be(GoalStatus.Completed);
        g.CompletedAt.Should().Be(Now);
        g.UpdateProgress(80, null, Now);
        g.Status.Should().Be(GoalStatus.InProgress);
        g.CompletedAt.Should().BeNull();
        g.Invoking(x => x.UpdateProgress(101, null, Now)).Should().Throw<DomainException>();
        g.Cancel();
        g.Invoking(x => x.UpdateProgress(10, null, Now)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Rating_needs_comments_except_for_sign_off()
    {
        var v = new RateAppraisalCommandValidator();
        v.Validate(new RateAppraisalCommand(FakeEntityIdResolver.Uuid(1), AppraisalStep.SelfReview, 4, "")).IsValid.Should().BeFalse();
        v.Validate(new RateAppraisalCommand(FakeEntityIdResolver.Uuid(1), AppraisalStep.SelfReview, 0, "ok")).IsValid.Should().BeFalse();
        v.Validate(new RateAppraisalCommand(FakeEntityIdResolver.Uuid(1), AppraisalStep.ManagerReview, 3, "ok")).IsValid.Should().BeTrue();
        v.Validate(new RateAppraisalCommand(FakeEntityIdResolver.Uuid(1), AppraisalStep.Finalize, 3, null)).IsValid.Should().BeTrue();
    }
}
