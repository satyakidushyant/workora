using FluentAssertions;
using Workora.Application.Features.Training.Commands;
using Workora.Application.Features.Training.Common;
using Workora.Application.Features.Training.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Application.UnitTests.Features.Training;

public class TrainingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 4);
    private static readonly DateOnly Start = new(2026, 12, 10);

    // HR is employee 3; manager 4 has reports 10 and 11; employee 12 reports to nobody here.
    private static TrainingActor Hr => new(3, "Hana K", true, true, new HashSet<int>());
    private static TrainingActor Manager => new(4, "Ravi K", false, false, new HashSet<int> { 10, 11 });
    private static TrainingActor Employee(int id) => new(id, $"E{id}", false, false, new HashSet<int>());
    // The seeded Employee role holds training.view.
    private static TrainingActor Viewer => new(13, "Vera K", true, false, new HashSet<int>());

    private static TrainingProgram Program(int? capacity = 3, bool selfEnrol = true) =>
        TrainingProgram.Create(1, " Excel for analysts ", " ", TrainingCategory.Technical, TrainingMode.Classroom, "Asha R", null,
            Start, Start.AddDays(1), capacity, selfEnrol);

    [Fact]
    public void Program_checks_its_details()
    {
        var p = Program();
        p.Title.Should().Be("Excel for analysts");
        p.Description.Should().BeNull();
        p.Status.Should().Be(TrainingProgramStatus.Draft);
        p.Invoking(x => x.Update("t", null, TrainingCategory.Other, TrainingMode.Online, "x", null, Start, Start.AddDays(-1), null, false))
            .Should().Throw<DomainException>();
        p.Invoking(x => x.Update("t", null, TrainingCategory.Other, TrainingMode.Online, " ", null, Start, Start, null, false))
            .Should().Throw<DomainException>();
        p.Invoking(x => x.Update("t", null, TrainingCategory.Other, TrainingMode.Online, "x", null, Start, Start, 0, false))
            .Should().Throw<DomainException>();
        p.Invoking(x => x.Update("t", null, TrainingCategory.Other, TrainingMode.Online, "x", null, Start, Start.AddDays(400), null, false))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void Seats_are_limited_and_withdrawn_seats_come_back()
    {
        var p = Program(capacity: 2);
        p.Enrol(new[] { 10, 11 }, "Hana K", Now).Should().HaveCount(2);
        p.SeatsLeft.Should().Be(0);
        p.Invoking(x => x.Enrol(new[] { 12 }, "Hana K", Now)).Should().Throw<DomainException>();
        p.Enrol(new[] { 10 }, "Hana K", Now).Should().BeEmpty("already enrolled people are skipped");

        p.LiveEnrollmentOf(10)!.Withdraw();
        p.SeatsLeft.Should().Be(1);
        p.Enrol(new[] { 10 }, null, Now).Should().HaveCount(1);
        p.Enrollments.Should().HaveCount(2, "rejoining reuses the row");
        p.LiveEnrollmentOf(10)!.NominatedByName.Should().BeNull();
        p.Invoking(x => x.Update("t", null, TrainingCategory.Other, TrainingMode.Online, "x", null, Start, Start, 1, false))
            .Should().Throw<DomainException>("two people are enrolled");
    }

    [Fact]
    public void Completing_marks_everyone_still_enrolled_and_freezes_the_program()
    {
        var p = Program();
        p.Publish();
        p.Enrol(new[] { 10, 11 }, "Hana K", Now);
        p.LiveEnrollmentOf(11)!.RecordOutcome(false, null, Now);
        p.Invoking(x => x.Complete(Today, Now)).Should().Throw<DomainException>("it has not started");
        p.Complete(Start, Now);
        p.Status.Should().Be(TrainingProgramStatus.Completed);
        p.LiveEnrollmentOf(10)!.Status.Should().Be(TrainingEnrollmentStatus.Completed);
        p.LiveEnrollmentOf(11)!.Status.Should().Be(TrainingEnrollmentStatus.NotCompleted);
        p.Invoking(x => x.Enrol(new[] { 12 }, "Hana K", Now)).Should().Throw<DomainException>();
        p.Invoking(x => x.Cancel("late")).Should().Throw<DomainException>();
    }

    [Fact]
    public void Outcome_score_and_feedback_rules()
    {
        var p = Program();
        p.Publish();
        var e = p.Enrol(new[] { 10 }, "Hana K", Now)[0];
        e.Invoking(x => x.GiveFeedback(5, null, Now)).Should().Throw<DomainException>("not completed yet");
        e.Invoking(x => x.RecordOutcome(true, 101, Now)).Should().Throw<DomainException>();
        e.RecordOutcome(true, 88, Now);
        e.Score.Should().Be(88);
        e.Invoking(x => x.GiveFeedback(6, null, Now)).Should().Throw<DomainException>();
        e.GiveFeedback(4, "  Useful  ", Now);
        e.Feedback.Should().Be("Useful");
        e.Invoking(x => x.GiveFeedback(5, null, Now)).Should().Throw<DomainException>("only once");
        p.AverageRating.Should().Be(4);
        e.RecordOutcome(false, 50, Now);
        e.Score.Should().BeNull();
        e.Rating.Should().BeNull("feedback goes with the completion");
    }

    [Fact]
    public void Drafts_are_for_hr_only_and_sign_ups_close_at_the_start()
    {
        var p = Program();
        Hr.CanSee(p).Should().BeTrue();
        Employee(12).CanSee(p).Should().BeFalse();
        Hr.Actions(p, Today).Publish.Should().BeTrue();
        Employee(12).Actions(p, Today).Enrol.Should().BeFalse();

        p.Publish();
        Employee(12).CanSee(p).Should().BeTrue("it takes sign-ups");
        Employee(12).Actions(p, Today).Enrol.Should().BeTrue();
        Employee(12).Actions(p, Start).Enrol.Should().BeFalse("it has started");
        Hr.Actions(p, Today).Complete.Should().BeFalse("it has not started");
        Hr.Actions(p, Start).Complete.Should().BeTrue();

        var closed = Program(selfEnrol: false);
        Viewer.CanSee(closed).Should().BeFalse("training.view does not show drafts");
        closed.Publish();
        Employee(12).CanSee(closed).Should().BeFalse();
        Employee(12).Actions(closed, Today).Enrol.Should().BeFalse();
        Viewer.CanSee(closed).Should().BeTrue();
        closed.Enrol(new[] { 12 }, "Hana K", Now);
        Viewer.SeesEnrollment(closed.LiveEnrollmentOf(12)!).Should().BeFalse("training.view does not show other people's seats");
        Manager.CanSee(closed).Should().BeTrue("managers open announced programs to nominate");
    }

    [Fact]
    public void Managers_nominate_and_withdraw_their_reports_and_see_only_them()
    {
        var p = Program();
        Manager.Actions(p, Today).Nominate.Should().BeFalse("a draft is not announced");
        p.Publish();
        Manager.Actions(p, Today).Nominate.Should().BeTrue();
        Employee(12).Actions(p, Today).Nominate.Should().BeFalse();

        p.Enrol(new[] { 10, 12 }, "Hana K", Now);
        var report = p.LiveEnrollmentOf(10)!;
        var other = p.LiveEnrollmentOf(12)!;
        Manager.SeesEnrollment(report).Should().BeTrue();
        Manager.SeesEnrollment(other).Should().BeFalse();
        Manager.Actions(p, report, Today).Withdraw.Should().BeTrue();
        Manager.Actions(p, report, Start).Withdraw.Should().BeFalse("it has started");
        Manager.Actions(p, report, Start).RecordOutcome.Should().BeFalse();
        Hr.Actions(p, report, Start).Withdraw.Should().BeTrue();
        Hr.Actions(p, report, Today).RecordOutcome.Should().BeFalse("it has not started");
        Hr.Actions(p, report, Start).RecordOutcome.Should().BeTrue();
        Employee(12).Actions(p, other, Today).Withdraw.Should().BeTrue();
        Employee(12).Actions(p, report, Today).Withdraw.Should().BeFalse();
    }

    [Fact]
    public void Validators_check_requests()
    {
        var program = new CreateTrainingProgramCommandValidator();
        var ok = new CreateTrainingProgramCommand("Excel", null, TrainingCategory.Technical, TrainingMode.Online, "Asha", null, Start, Start, null, true);
        program.Validate(ok).IsValid.Should().BeTrue();
        program.Validate(ok with { EndDate = Start.AddDays(-1) }).IsValid.Should().BeFalse();
        program.Validate(ok with { Capacity = 0 }).IsValid.Should().BeFalse();
        program.Validate(ok with { Category = (TrainingCategory)99 }).IsValid.Should().BeFalse();

        new MoveTrainingProgramCommandValidator().Validate(new MoveTrainingProgramCommand(FakeEntityIdResolver.Uuid(1), TrainingProgramMove.Cancel, " ")).IsValid.Should().BeFalse();
        new MoveTrainingProgramCommandValidator().Validate(new MoveTrainingProgramCommand(FakeEntityIdResolver.Uuid(1), TrainingProgramMove.Publish)).IsValid.Should().BeTrue();
        new NominateForTrainingCommandValidator().Validate(new NominateForTrainingCommand(FakeEntityIdResolver.Uuid(1), Array.Empty<Guid>(), null)).IsValid.Should().BeFalse();
        new NominateForTrainingCommandValidator().Validate(new NominateForTrainingCommand(FakeEntityIdResolver.Uuid(1), Array.Empty<Guid>(), Guid.NewGuid())).IsValid.Should().BeTrue();
        new GiveTrainingFeedbackCommandValidator().Validate(new GiveTrainingFeedbackCommand(FakeEntityIdResolver.Uuid(1), 0, null)).IsValid.Should().BeFalse();
        new RecordTrainingOutcomeCommandValidator().Validate(new RecordTrainingOutcomeCommand(FakeEntityIdResolver.Uuid(1), true, -1)).IsValid.Should().BeFalse();
    }
}
