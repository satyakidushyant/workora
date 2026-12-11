using FluentAssertions;
using Workora.Application.Features.Announcements.Commands;
using Workora.Application.Features.Announcements.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Announcements;

/// <summary>Input checks of announcements, with the field names the client sees.</summary>
public class AnnouncementValidatorTests
{
    private static readonly DateOnly Start = new(2026, 12, 11);

    private static CreateAnnouncementCommand Create(string title = "Office closed", string body = "The office is closed on Friday.", Guid? branchId = null,
        DateOnly? startsOn = null, DateOnly? endsOn = null) =>
        new(title, body, branchId, startsOn ?? Start, endsOn, false);

    [Fact]
    public void A_title_must_be_two_to_a_hundred_and_fifty_characters()
    {
        var validator = new CreateAnnouncementCommandValidator();

        validator.Validate(Create(title: "")).Errors.Should().ContainSingle(e => e.PropertyName == "Title" && e.ErrorMessage == AnnouncementMessages.TitleRequired);
        validator.Validate(Create(title: " A ")).Errors.Should().ContainSingle(e => e.PropertyName == "Title");
        validator.Validate(Create(title: new string('a', 151))).Errors.Should().ContainSingle(e => e.PropertyName == "Title");
        validator.Validate(Create(title: new string('a', 150))).IsValid.Should().BeTrue();
    }

    [Fact]
    public void The_text_is_needed_and_at_most_two_thousand_characters()
    {
        var validator = new CreateAnnouncementCommandValidator();

        validator.Validate(Create(body: "  ")).Errors.Should().ContainSingle(e => e.PropertyName == "Body" && e.ErrorMessage == AnnouncementMessages.BodyRequired);
        validator.Validate(Create(body: new string('b', 2001))).Errors.Should().ContainSingle(e => e.PropertyName == "Body");
        validator.Validate(Create(body: "x")).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Dates_and_branch_are_checked()
    {
        var validator = new CreateAnnouncementCommandValidator();

        validator.Validate(Create(startsOn: default(DateOnly))).Errors.Should().ContainSingle(e => e.PropertyName == "StartsOn");
        validator.Validate(Create(endsOn: Start.AddDays(-1))).Errors
            .Should().ContainSingle(e => e.PropertyName == "EndsOn" && e.ErrorMessage == AnnouncementMessages.EndsBeforeStart);
        validator.Validate(Create(endsOn: Start)).IsValid.Should().BeTrue();
        validator.Validate(Create(branchId: Guid.Empty)).Errors.Should().ContainSingle(e => e.PropertyName == "BranchId");
        validator.Validate(Create(branchId: Guid.NewGuid(), endsOn: Start.AddDays(30))).IsValid.Should().BeTrue();
    }

    [Fact]
    public void A_change_needs_the_announcement_and_the_same_rules()
    {
        var validator = new UpdateAnnouncementCommandValidator();

        validator.Validate(new UpdateAnnouncementCommand(Guid.Empty, "Title", "Body", null, Start, null, true)).Errors
            .Should().ContainSingle(e => e.PropertyName == "Uuid");
        validator.Validate(new UpdateAnnouncementCommand(Guid.NewGuid(), "T", "Body", null, Start, null, true)).Errors
            .Should().ContainSingle(e => e.PropertyName == "Title");
        new DeleteAnnouncementCommandValidator().Validate(new DeleteAnnouncementCommand(Guid.Empty)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void The_entity_refuses_an_end_before_the_start_and_trims_the_text()
    {
        var act = () => Announcement.Create(1, null, "Title", "Body", Start, Start.AddDays(-1), false, null, "HR");
        act.Should().Throw<DomainException>().WithMessage(AnnouncementMessages.EndsBeforeStart);

        var a = Announcement.Create(1, null, "  Title  ", "  Body  ", Start, null, true, null, "  HR  ");
        (a.Title, a.Body, a.CreatedByName, a.IsPinned).Should().Be(("Title", "Body", "HR", true));
    }
}
