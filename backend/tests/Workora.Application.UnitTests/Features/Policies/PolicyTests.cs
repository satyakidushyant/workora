using FluentAssertions;
using Workora.Application.Common.Models;
using Workora.Application.Features.Policies.Commands;
using Workora.Application.Features.Policies.Common;
using Workora.Application.Features.Policies.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Application.UnitTests.Features.Policies;

public class PolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 4);

    private static PolicyActor Hr => new(3, "Hana K", true, true);
    private static PolicyActor Employee => new(10, "Asha K", true, false);
    private static PolicyActor HrWithoutEmployee => new(null, "Owner", true, true);

    private static Policy Draft(string? content = "Twenty days of paid leave a year.") =>
        Policy.Create(1, " Leave policy ", PolicyCategory.LeaveAndAttendance, " How leave works ", true, content, Today);

    private static Policy Published()
    {
        var p = Draft();
        p.Publish("Hana K", Now);
        return p;
    }

    [Fact]
    public void Policy_starts_as_a_draft_with_its_first_version()
    {
        var p = Draft();
        p.Title.Should().Be("Leave policy");
        p.Summary.Should().Be("How leave works");
        p.Status.Should().Be(PolicyStatus.Draft);
        p.CurrentVersionNumber.Should().Be(0);
        p.Current.Should().BeNull();
        p.Draft!.Number.Should().Be(1);
        p.Draft.Content.Should().Be("Twenty days of paid leave a year.");
        p.Invoking(x => x.Update(" ", PolicyCategory.Other, null, true)).Should().Throw<DomainException>();
        p.Invoking(x => x.Update("Leave", (PolicyCategory)99, null, true)).Should().Throw<DomainException>();
        p.Invoking(x => x.DiscardDraft()).Should().Throw<DomainException>("the first version is deleted with the policy");
    }

    [Fact]
    public void Publishing_needs_text_or_a_file()
    {
        var p = Draft(content: "  ");
        p.Draft!.Content.Should().BeNull();
        p.Invoking(x => x.Publish("Hana K", Now)).Should().Throw<DomainException>();
        p.AttachDraftFile("k1", "leave.pdf", "application/pdf", 1000);
        p.Publish("Hana K", Now);
        p.Status.Should().Be(PolicyStatus.Published);
        p.Current!.HasFile.Should().BeTrue();
        p.Current.PublishedByName.Should().Be("Hana K");
        p.Draft.Should().BeNull();
    }

    [Fact]
    public void A_new_version_is_drafted_from_the_current_one_and_published_over_it()
    {
        var p = Published();
        p.Invoking(x => x.SaveDraft("x", null, Today)).Should().Throw<DomainException>("there is no draft");
        p.StartNewVersion(Today.AddDays(1));
        p.Invoking(x => x.StartNewVersion(Today)).Should().Throw<DomainException>("one draft at a time");
        p.Draft!.Number.Should().Be(2);
        p.Draft.Content.Should().Be("Twenty days of paid leave a year.");
        p.SaveDraft("Twenty-two days of paid leave a year.", " Two more days ", Today.AddDays(1));
        p.CurrentVersionNumber.Should().Be(1, "the draft is not in force yet");
        p.Publish("Hana K", Now);
        p.CurrentVersionNumber.Should().Be(2);
        p.Current!.ChangeNote.Should().Be("Two more days");
        p.Versions.Count(v => v.IsPublished).Should().Be(2);

        p.StartNewVersion(Today);
        p.DiscardDraft();
        p.Draft.Should().BeNull();
        p.CurrentVersionNumber.Should().Be(2);
    }

    [Fact]
    public void Archive_restore_and_delete()
    {
        var draft = Draft();
        draft.Invoking(x => x.Archive()).Should().Throw<DomainException>();
        draft.Delete(Now);
        draft.IsDeleted.Should().BeTrue();

        var p = Published();
        p.Invoking(x => x.Delete(Now)).Should().Throw<DomainException>("a published policy is archived instead");
        p.Archive();
        p.Status.Should().Be(PolicyStatus.Archived);
        p.Invoking(x => x.Update("Leave", PolicyCategory.Other, null, true)).Should().Throw<DomainException>();
        p.Invoking(x => x.Archive()).Should().Throw<DomainException>();
        p.Restore();
        p.Status.Should().Be(PolicyStatus.Published);
        p.Invoking(x => x.Restore()).Should().Throw<DomainException>();
    }

    [Fact]
    public void Acknowledgment_is_of_the_current_version_of_a_published_policy_that_asks_for_it()
    {
        FluentActions.Invoking(() => PolicyAcknowledgment.Create(Draft(), 10, Now)).Should().Throw<DomainException>();
        var noAsk = Policy.Create(1, "Dress code", PolicyCategory.Conduct, null, false, "Smart casual.", Today);
        noAsk.Publish("Hana K", Now);
        FluentActions.Invoking(() => PolicyAcknowledgment.Create(noAsk, 10, Now)).Should().Throw<DomainException>();
        var a = PolicyAcknowledgment.Create(Published(), 10, Now);
        a.EmployeeId.Should().Be(10);
        a.CompanyId.Should().Be(1);
    }

    [Fact]
    public void Who_sees_and_does_what()
    {
        var draft = Draft();
        Hr.CanSee(draft).Should().BeTrue();
        Employee.CanSee(draft).Should().BeFalse("drafts are HR's");
        var hr = Hr.Actions(draft, false);
        hr.Publish.Should().BeTrue();
        hr.Delete.Should().BeTrue();
        hr.DiscardDraft.Should().BeFalse();
        hr.Acknowledge.Should().BeFalse("only published policies are acknowledged");

        var p = Published();
        Employee.CanSee(p).Should().BeTrue();
        var mine = Employee.Actions(p, false);
        mine.Acknowledge.Should().BeTrue();
        mine.Edit.Should().BeFalse();
        mine.Publish.Should().BeFalse();
        Employee.Actions(p, true).Acknowledge.Should().BeFalse("already acknowledged");
        HrWithoutEmployee.Actions(p, false).Acknowledge.Should().BeFalse("only employees acknowledge");
        Hr.Actions(p, false).NewVersion.Should().BeTrue();
        Hr.Actions(p, false).Archive.Should().BeTrue();

        p.Archive();
        Employee.CanSee(p).Should().BeFalse();
        Hr.Actions(p, false).Restore.Should().BeTrue();
        Hr.Actions(p, false).Edit.Should().BeFalse();
    }

    [Fact]
    public void Validators_check_the_input()
    {
        new CreatePolicyCommandValidator().Validate(new CreatePolicyCommand("Leave", PolicyCategory.Other, null, true, "Text", null)).IsValid.Should().BeTrue();
        new CreatePolicyCommandValidator().Validate(new CreatePolicyCommand(" ", PolicyCategory.Other, null, true, null, null)).IsValid.Should().BeFalse();
        new CreatePolicyCommandValidator().Validate(new CreatePolicyCommand("Leave", (PolicyCategory)0, null, true, null, null)).IsValid.Should().BeFalse();
        new SavePolicyDraftCommandValidator().Validate(new SavePolicyDraftCommand(FakeEntityIdResolver.Uuid(1), null, new string('x', 1001), null)).IsValid.Should().BeFalse();

        var file = new SetPolicyDraftFileCommandValidator();
        file.Validate(new SetPolicyDraftFileCommand(FakeEntityIdResolver.Uuid(1), new UploadedFile(Stream.Null, "leave.pdf", "application/pdf", 100))).IsValid.Should().BeTrue();
        file.Validate(new SetPolicyDraftFileCommand(FakeEntityIdResolver.Uuid(1), new UploadedFile(Stream.Null, "leave.png", "image/png", 100))).IsValid.Should().BeFalse();
        file.Validate(new SetPolicyDraftFileCommand(FakeEntityIdResolver.Uuid(1), new UploadedFile(Stream.Null, "leave.pdf", "application/pdf", 0))).IsValid.Should().BeFalse();
        file.Validate(new SetPolicyDraftFileCommand(FakeEntityIdResolver.Uuid(1), null)).IsValid.Should().BeFalse();
        file.Validate(new SetPolicyDraftFileCommand(FakeEntityIdResolver.Uuid(1), null, Remove: true)).IsValid.Should().BeTrue();
        new AcknowledgePolicyCommandValidator().Validate(new AcknowledgePolicyCommand(FakeEntityIdResolver.Uuid(1), 0)).IsValid.Should().BeFalse();
    }
}
