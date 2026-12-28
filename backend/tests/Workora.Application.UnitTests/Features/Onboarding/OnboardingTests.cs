using FluentAssertions;
using Workora.Application.Common.Models;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Application.Features.Onboarding.Common;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Application.Features.Onboarding.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.Onboarding;

public class OnboardingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Joining = new(2026, 12, 7);

    // HR (employee 3) runs onboarding; employee 10 is the new joiner, managed by employee 4; employee 5 has nothing to do with it.
    private static OnboardingActor Hr => new(3, "Hana K", true, true);
    private static OnboardingActor Viewer => new(6, "Vera K", true, false);
    private static OnboardingActor Joiner => new(10, "Asha R", false, false);
    private static OnboardingActor Manager => new(4, "Ravi K", false, false);
    private static OnboardingActor Stranger => new(5, "Mona K", false, false);

    private static List<OnboardingChecklist> Checklist() => new()
    {
        OnboardingChecklist.Create(1, "Hand in your PAN card", null, OnboardingOwner.Employee, true, 0, OnboardingDocument.Pan, 1),
        OnboardingChecklist.Create(1, "Read the policies", null, OnboardingOwner.Employee, true, 3, null, 2),
        OnboardingChecklist.Create(1, "Hand over the laptop", null, OnboardingOwner.It, true, -1, null, 3),
        OnboardingChecklist.Create(1, "Plan the first week", null, OnboardingOwner.Manager, false, 1, null, 4),
    };

    private static Domain.Entities.Onboarding Started()
    {
        var o = Domain.Entities.Onboarding.Start(1, 10, Joining, Checklist());
        var employee = Employee.Create(1, "E10", "Asha", "Rao", EmailAddress.Create("e10@example.com"),
            null, "N10", new DateOnly(1995, 1, 1), Gender.Female, MaritalStatus.Single, Joining, 1, 1, 1);
        typeof(Employee).GetProperty(nameof(Employee.Id))!.SetValue(employee, 10);
        typeof(Employee).GetProperty(nameof(Employee.ManagerId))!.SetValue(employee, 4);
        typeof(Domain.Entities.Onboarding).GetProperty(nameof(Domain.Entities.Onboarding.Employee))!.SetValue(o, employee);
        return o;
    }

    private static OnboardingItem Item(Domain.Entities.Onboarding o, string startsWith) => o.Items.Single(i => i.Title.StartsWith(startsWith));

    [Fact]
    public void Checklist_item_checks_title_and_due_day_and_can_be_removed()
    {
        var c = OnboardingChecklist.Create(1, "  Issue the ID card ", " ", OnboardingOwner.Admin, true, 3, null, 1);
        c.Title.Should().Be("Issue the ID card");
        c.Description.Should().BeNull();
        c.Invoking(x => x.Update(" ", null, OnboardingOwner.Hr, true, 0, null)).Should().Throw<DomainException>();
        c.Invoking(x => x.Update("t", null, OnboardingOwner.Hr, true, 91, null)).Should().Throw<DomainException>();
        c.Invoking(x => x.Update("t", null, OnboardingOwner.Hr, true, -31, null)).Should().Throw<DomainException>();
        c.Remove();
        c.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Start_copies_the_checklist_in_order_with_due_dates()
    {
        var checklist = Checklist();
        checklist[1].Remove();
        var o = Domain.Entities.Onboarding.Start(1, 10, Joining, checklist);
        o.Status.Should().Be(OnboardingStatus.InProgress);
        o.Items.Select(i => i.Title).Should().Equal("Hand in your PAN card", "Hand over the laptop", "Plan the first week");
        Item(o, "Hand over").DueDate.Should().Be(Joining.AddDays(-1));
        o.NextDueDate.Should().Be(Joining.AddDays(-1));
        o.OverdueCount(Joining).Should().Be(1);

        checklist.ForEach(c => c.Remove());
        FluentActions.Invoking(() => Domain.Entities.Onboarding.Start(1, 10, Joining, checklist)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Document_is_handed_in_sent_back_and_accepted()
    {
        var o = Started();
        var pan = Item(o, "Hand in your PAN");
        Item(o, "Read").Invoking(i => i.Submit("k", "a.pdf", "application/pdf", Now)).Should().Throw<DomainException>("it takes no document");
        pan.Invoking(i => i.SendBack("blurry")).Should().Throw<DomainException>("nothing was handed in");

        pan.Submit("k1", "pan.jpg", "image/jpeg", Now);
        pan.Status.Should().Be(OnboardingItemStatus.Submitted);
        o.ToCheckCount.Should().Be(1);
        pan.Invoking(i => i.SendBack(" ")).Should().Throw<DomainException>();
        pan.SendBack(" Blurry photo ");
        pan.Status.Should().Be(OnboardingItemStatus.Pending);
        pan.Note.Should().Be("Blurry photo");
        pan.HasFile.Should().BeTrue();

        pan.Submit("k2", "pan.pdf", "application/pdf", Now);
        pan.Note.Should().BeNull();
        pan.Complete("Hana K", Now);
        pan.Status.Should().Be(OnboardingItemStatus.Done);
        pan.CompletedByName.Should().Be("Hana K");
        pan.Invoking(i => i.Submit("k3", "x.pdf", "application/pdf", Now)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Only_optional_items_can_be_waived()
    {
        var o = Started();
        Item(o, "Hand over").Invoking(i => i.Waive("remote", "Hana K", Now)).Should().Throw<DomainException>();
        var plan = Item(o, "Plan");
        plan.Invoking(i => i.Waive(" ", "Hana K", Now)).Should().Throw<DomainException>();
        plan.Waive("Team is away", "Hana K", Now);
        plan.Status.Should().Be(OnboardingItemStatus.Waived);
        plan.IsOverdue(Joining.AddDays(30)).Should().BeFalse();
    }

    [Fact]
    public void Completes_when_everything_is_closed_and_reopens_with_an_item()
    {
        var o = Started();
        var pan = Item(o, "Hand in your PAN");
        pan.Submit("k", "pan.pdf", "application/pdf", Now);
        foreach (var i in o.Items.Where(i => i.IsMandatory)) i.Complete("Hana K", Now);
        o.Refresh(Now);
        o.Status.Should().Be(OnboardingStatus.InProgress, "the optional item is still open");

        Item(o, "Plan").Waive("Not needed", "Hana K", Now);
        o.Refresh(Now);
        o.Status.Should().Be(OnboardingStatus.Completed);
        o.CompletedAt.Should().Be(Now);
        o.NextDueDate.Should().BeNull();

        pan.Reopen();
        pan.Status.Should().Be(OnboardingItemStatus.Submitted, "the handed-in document waits for a check again");
        o.Refresh(Now);
        o.Status.Should().Be(OnboardingStatus.InProgress);
        o.CompletedAt.Should().BeNull();
        Item(o, "Read").Invoking(i => i.Reopen()).Should().NotThrow();
        Item(o, "Read").Invoking(i => i.Reopen()).Should().Throw<DomainException>("it is open");
    }

    [Fact]
    public void Cancelled_onboarding_is_frozen()
    {
        var o = Started();
        o.Invoking(x => x.Cancel(" ")).Should().Throw<DomainException>();
        o.Cancel("Did not join");
        o.Status.Should().Be(OnboardingStatus.Cancelled);
        o.Invoking(x => x.Cancel("again")).Should().Throw<DomainException>();
        o.Invoking(x => x.AddItem("Extra", null, OnboardingOwner.Hr, true, Joining, null, Now)).Should().Throw<DomainException>();
        Hr.Actions(o).Should().Be(new OnboardingActionsDto(false, false));
        Hr.Actions(o, Item(o, "Hand in your PAN")).Should().Match<OnboardingItemActionsDto>(a => !a.Upload && !a.Complete && !a.Waive && !a.Reopen);
    }

    [Fact]
    public void Added_item_goes_last_and_reopens_a_completed_onboarding()
    {
        var o = Started();
        foreach (var i in o.Items) i.Complete("Hana K", Now);
        o.Refresh(Now);
        o.Status.Should().Be(OnboardingStatus.Completed);
        var extra = o.AddItem(" Sign the NDA ", null, OnboardingOwner.Employee, true, Joining.AddDays(2), null, Now);
        extra.Title.Should().Be("Sign the NDA");
        extra.SortOrder.Should().Be(5);
        o.Status.Should().Be(OnboardingStatus.InProgress);
    }

    [Fact]
    public void Who_may_do_what()
    {
        var o = Started();
        var pan = Item(o, "Hand in your PAN");
        var read = Item(o, "Read");
        var laptop = Item(o, "Hand over");
        var plan = Item(o, "Plan");

        Hr.CanSee(o).Should().BeTrue();
        Viewer.CanSee(o).Should().BeTrue();
        Joiner.CanSee(o).Should().BeTrue();
        Manager.CanSee(o).Should().BeTrue();
        Stranger.CanSee(o).Should().BeFalse();
        Hr.Actions(o).Should().Be(new OnboardingActionsDto(true, true));
        Viewer.Actions(o).Should().Be(new OnboardingActionsDto(false, false));

        Hr.Actions(o, pan).Should().Match<OnboardingItemActionsDto>(a => a.Upload && a.Complete && !a.SendBack && !a.Waive && !a.Download);
        Joiner.Actions(o, pan).Should().Match<OnboardingItemActionsDto>(a => a.Upload && !a.Complete, "HR checks documents");
        Joiner.Actions(o, read).Complete.Should().BeTrue();
        Joiner.Actions(o, laptop).Complete.Should().BeFalse("IT hands over the laptop");
        Manager.Actions(o, plan).Complete.Should().BeTrue();
        Manager.Actions(o, read).Complete.Should().BeFalse();
        Hr.Actions(o, plan).Waive.Should().BeTrue();
        Hr.Actions(o, read).Waive.Should().BeFalse("it is required");

        pan.Submit("k", "pan.pdf", "application/pdf", Now);
        Hr.Actions(o, pan).Should().Match<OnboardingItemActionsDto>(a => a.SendBack && a.Complete && a.Download);
        Joiner.Actions(o, pan).Should().Match<OnboardingItemActionsDto>(a => a.Download && a.Upload && !a.SendBack);
        Viewer.Actions(o, pan).Should().Match<OnboardingItemActionsDto>(a => a.Download && !a.SendBack && !a.Complete);
        Manager.Actions(o, pan).Download.Should().BeFalse("documents are for HR and the joiner");
    }

    [Fact]
    public void Validators_check_reasons_files_and_due_days()
    {
        var move = new MoveOnboardingItemCommandValidator();
        move.Validate(new MoveOnboardingItemCommand(FakeEntityIdResolver.Uuid(1), OnboardingItemMove.SendBack, " ")).IsValid.Should().BeFalse();
        move.Validate(new MoveOnboardingItemCommand(FakeEntityIdResolver.Uuid(1), OnboardingItemMove.Waive, null)).IsValid.Should().BeFalse();
        move.Validate(new MoveOnboardingItemCommand(FakeEntityIdResolver.Uuid(1), OnboardingItemMove.Complete, null)).IsValid.Should().BeTrue();

        var upload = new UploadOnboardingDocumentCommandValidator();
        upload.Validate(new UploadOnboardingDocumentCommand(FakeEntityIdResolver.Uuid(1), null)).IsValid.Should().BeFalse();
        upload.Validate(new UploadOnboardingDocumentCommand(FakeEntityIdResolver.Uuid(1), new UploadedFile(Stream.Null, "pan.exe", "", 10))).IsValid.Should().BeFalse();
        upload.Validate(new UploadOnboardingDocumentCommand(FakeEntityIdResolver.Uuid(1), new UploadedFile(Stream.Null, "pan.pdf", "", 6 * 1024 * 1024))).IsValid.Should().BeFalse();
        upload.Validate(new UploadOnboardingDocumentCommand(FakeEntityIdResolver.Uuid(1), new UploadedFile(Stream.Null, "PAN.JPG", "", 1000))).IsValid.Should().BeTrue();

        var item = new CreateChecklistItemCommandValidator();
        item.Validate(new CreateChecklistItemCommand("ID card", null, OnboardingOwner.Admin, true, 91, null)).IsValid.Should().BeFalse();
        item.Validate(new CreateChecklistItemCommand("ID card", null, (OnboardingOwner)9, true, 3, null)).IsValid.Should().BeFalse();
        item.Validate(new CreateChecklistItemCommand("ID card", null, OnboardingOwner.Admin, true, 3, OnboardingDocument.Photo)).IsValid.Should().BeTrue();
    }
}
