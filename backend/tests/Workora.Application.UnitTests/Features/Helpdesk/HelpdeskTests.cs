using FluentAssertions;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Application.Features.Helpdesk.Common;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Application.Features.Helpdesk.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;

namespace Workora.Application.UnitTests.Features.Helpdesk;

public class HelpdeskTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    // Employee 2 raises a ticket; HR agent is employee 3; employee 4 handles tickets they are given.
    private static HelpdeskTicket Raised() =>
        HelpdeskTicket.Create(1, "TKT-2026-0001", 2, TicketCategory.Payroll, " Missing payslip ", " January payslip is not there ", TicketPriority.High);

    private static HelpdeskActor Raiser => new(2, 20, "Asha K", false);
    private static HelpdeskActor Agent => new(3, 30, "Hana K", true);
    private static HelpdeskActor Helper => new(4, 40, "Ravi K", false);
    private static HelpdeskActor Stranger => new(5, 50, "Mona K", false);

    [Fact]
    public void New_ticket_waits_in_the_queue()
    {
        var t = Raised();
        t.Subject.Should().Be("Missing payslip");
        t.Description.Should().Be("January payslip is not there");
        t.Status.Should().Be(TicketStatus.Open);
        t.IsOpen.Should().BeTrue();
        Raiser.Actions(t).Should().Match<TicketActionsDto>(a => a.Reply && a.Close && !a.Assign && !a.Resolve && !a.Note && !a.Triage);
        Agent.Actions(t).Should().Match<TicketActionsDto>(a => a.Assign && a.Take && a.Triage && a.Note && !a.Resolve && !a.Start);
        Stranger.CanSee(t).Should().BeFalse();
        Helper.CanSee(t).Should().BeFalse();
    }

    [Fact]
    public void Agent_assigns_helper_who_works_and_resolves_then_employee_closes()
    {
        var t = Raised();
        t.Assign(4);
        t.Status.Should().Be(TicketStatus.Assigned);
        Helper.CanSee(t).Should().BeTrue();
        Helper.Actions(t).Should().Match<TicketActionsDto>(a => a.Start && a.Resolve && a.Note && a.Triage && !a.Assign && !a.Take);
        Agent.Actions(t).Take.Should().BeTrue("another agent can still take it over");

        t.Start();
        t.Status.Should().Be(TicketStatus.InProgress);
        t.Resolve("  Payslip re-issued ", Now);
        t.Status.Should().Be(TicketStatus.Resolved);
        t.ResolutionNotes.Should().Be("Payslip re-issued");
        t.ResolvedAt.Should().Be(Now);
        Raiser.Actions(t).Should().Match<TicketActionsDto>(a => a.Reopen && a.Close);
        Helper.Actions(t).Should().Match<TicketActionsDto>(a => a.Close && !a.Resolve && !a.Reopen);

        t.Reopen();
        t.Status.Should().Be(TicketStatus.InProgress, "it goes back to the agent who had it");
        t.ResolvedAt.Should().BeNull();
        t.Resolve("Sent by mail", Now);
        t.Close(Now);
        t.Status.Should().Be(TicketStatus.Closed);
        t.ClosedAt.Should().Be(Now);
        Raiser.Actions(t).Should().Match<TicketActionsDto>(a => !a.Reply && !a.Close && !a.Reopen);
        Agent.Actions(t).Should().Match<TicketActionsDto>(a => !a.Note && !a.Assign);
    }

    [Fact]
    public void Rules_the_ticket_itself_enforces()
    {
        var t = Raised();
        t.Invoking(x => x.Assign(2)).Should().Throw<DomainException>("the raiser cannot handle their own ticket");
        t.Invoking(x => x.Resolve("Done", Now)).Should().Throw<DomainException>("nobody has it yet");
        t.Invoking(x => x.Start()).Should().Throw<DomainException>();
        t.Invoking(x => x.Reopen()).Should().Throw<DomainException>();
        t.Assign(3);
        t.Invoking(x => x.Resolve("  ", Now)).Should().Throw<DomainException>();
        t.Close(Now);
        t.Invoking(x => x.Close(Now)).Should().Throw<DomainException>();
        t.Invoking(x => x.Triage(TicketCategory.Other, TicketPriority.Low)).Should().Throw<DomainException>();
        t.Invoking(x => x.Assign(4)).Should().Throw<DomainException>();
    }

    [Fact]
    public void An_agent_cannot_handle_their_own_ticket_or_read_its_notes()
    {
        var t = HelpdeskTicket.Create(1, "TKT-2026-0002", 3, TicketCategory.ITSupport, "Laptop", "Screen broken", TicketPriority.Medium);
        Agent.IsRaiser(t).Should().BeTrue();
        Agent.SeesNotes(t).Should().BeFalse();
        Agent.Actions(t).Should().Match<TicketActionsDto>(a => !a.Assign && !a.Take && !a.Triage && a.Reply && a.Close);
    }

    [Fact]
    public void Internal_notes_are_hidden_from_the_employee()
    {
        var t = Raised();
        t.AddComment(TicketCommentKind.Activity, 20, "Asha K", "Raised the ticket.");
        t.AddComment(TicketCommentKind.InternalNote, 30, "Hana K", "Check the bank file");
        t.AddComment(TicketCommentKind.Reply, 30, "Hana K", "Looking into it");

        TicketDetailDto.From(t, Raiser).Comments.Select(c => c.Kind).Should().Equal(TicketCommentKind.Activity, TicketCommentKind.Reply);
        TicketDetailDto.From(t, Agent).Comments.Should().HaveCount(3);
        TicketDetailDto.From(t, Agent).Comments.Last().IsMine.Should().BeTrue();
    }

    [Fact]
    public void Validators()
    {
        new CreateTicketCommandValidator().Validate(new CreateTicketCommand { Subject = "", Description = "x", Category = TicketCategory.Payroll }).Errors
            .Should().ContainSingle(e => e.PropertyName == "Subject");
        new CreateTicketCommandValidator().Validate(new CreateTicketCommand { Subject = "s", Description = "d" }).Errors
            .Should().ContainSingle(e => e.PropertyName == "Category", "a category must be chosen");
        var move = new MoveTicketCommandValidator();
        move.Validate(new MoveTicketCommand(FakeEntityIdResolver.Uuid(1), TicketMove.Resolve, " ")).IsValid.Should().BeFalse();
        move.Validate(new MoveTicketCommand(FakeEntityIdResolver.Uuid(1), TicketMove.Reopen, null)).IsValid.Should().BeFalse();
        move.Validate(new MoveTicketCommand(FakeEntityIdResolver.Uuid(1), TicketMove.Close, null)).IsValid.Should().BeTrue();
        new AddTicketCommentCommandValidator().Validate(new AddTicketCommentCommand(FakeEntityIdResolver.Uuid(1), "  ", false)).IsValid.Should().BeFalse();
    }
}
