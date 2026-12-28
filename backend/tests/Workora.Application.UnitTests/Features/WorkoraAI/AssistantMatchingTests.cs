using FluentAssertions;
using Xunit;
using Workora.Application.Features.Documents.DTOs;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Tasks.DTOs;
using Workora.Application.Features.WorkoraAI.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Enums;

namespace Workora.Application.UnitTests.Features.WorkoraAI;

public class AssistantMatchingTests
{
    [Theory]
    [InlineData("How many leaves do I have left?", AssistantTopic.LeaveBalance)]
    [InlineData("what's my casual leave balance", AssistantTopic.LeaveBalance)]
    [InlineData("Did I check in today?", AssistantTopic.AttendanceToday)]
    [InlineData("show my attendance", AssistantTopic.AttendanceMonth)]
    [InlineData("How many hours did I work this month?", AssistantTopic.AttendanceMonth)]
    [InlineData("When is my salary credited", AssistantTopic.Payslip)]
    [InlineData("Show me my latest payslip", AssistantTopic.Payslip)]
    [InlineData("What is the leave policy?", AssistantTopic.Policies)]
    [InlineData("Which of my documents expire soon?", AssistantTopic.Documents)]
    [InlineData("What tasks are overdue?", AssistantTopic.Tasks)]
    [InlineData("When is the next holiday?", AssistantTopic.Holidays)]
    public void A_question_is_matched_to_its_topic(string question, AssistantTopic topic)
    {
        AssistantIntentMatcher.Match(question).Topic.Should().Be(topic);
    }

    [Fact]
    public void A_policy_question_keeps_its_subject_as_the_search()
    {
        AssistantIntentMatcher.Match("What's our company's travel policy?").Search.Should().Be("travel");
        AssistantIntentMatcher.Match("Show me the policies").Search.Should().BeNull();
        AssistantIntentMatcher.Match("How many leaves do I have").Search.Should().BeNull("only policy questions search");
    }

    [Fact]
    public void Greetings_ask_for_help_and_anything_else_matches_nothing()
    {
        AssistantIntentMatcher.Match("Hi!").Should().Be(new AssistantMatch(null, null, true));
        AssistantIntentMatcher.Match("What can you do?").IsHelp.Should().BeTrue();
        AssistantIntentMatcher.Match("Write me a poem about the sea").Should().Be(new AssistantMatch(null, null, false));
        AssistantIntentMatcher.Match("What is today?").Topic.Should().Be(AssistantTopic.AttendanceToday, "today alone points at today's attendance");
        AssistantIntentMatcher.Match("this month").Topic.Should().BeNull("a month alone says nothing about attendance");
    }

    [Fact]
    public void Leave_balances_show_days_left_and_days_waiting()
    {
        var result = AssistantAnswers.LeaveBalance(new List<LeaveBalanceDto>
        {
            new() { LeaveTypeName = "Sick Leave", AllocatedDays = 6, UsedDays = 1, AvailableDays = 5 },
            new() { LeaveTypeName = "Casual Leave", AllocatedDays = 12, UsedDays = 2, PendingDays = 1.5m, AvailableDays = 8.5m }
        }, 2026);

        result.Reply.Should().Be("Here is your leave for 2026.");
        result.Facts.Select(f => (f.Label, f.Value)).Should().Equal(
            ("Casual Leave", "8.5 of 12 days left, 1.5 waiting for approval"),
            ("Sick Leave", "5 of 6 days left"));
        AssistantAnswers.LeaveBalance([], 2026).Reply.Should().Be("You have no leave balances for 2026 yet.");
    }

    [Fact]
    public void Only_open_tasks_are_listed_overdue_first()
    {
        TaskDto Task(string title, TaskItemStatus status, string due, bool overdue) => new(FakeEntityIdResolver.Uuid(1), title, null, TaskPriority.Medium, status, DateOnly.Parse(due), overdue,
            FakeEntityIdResolver.Uuid(1), "E1", "Asha", null, "Asha", true, DateTimeOffset.UnixEpoch, null, default!);

        var result = AssistantAnswers.Tasks(
        [
            Task("Write report", TaskItemStatus.ToDo, "2026-12-20", false),
            Task("File expenses", TaskItemStatus.InProgress, "2026-12-01", true),
            Task("Old work", TaskItemStatus.Completed, "2026-11-01", false)
        ]);

        result.Reply.Should().Be("Your open tasks: 2. Overdue: 1.");
        result.Facts.Select(f => (f.Label, f.Value)).Should().Equal(
            ("File expenses", "Overdue since 01 Dec 2026"),
            ("Write report", "Due 20 Dec 2026"));
    }

    [Fact]
    public void Documents_needing_attention_come_first()
    {
        DocumentDto Doc(string title, DocumentStatus status, int? daysToExpiry) => new(FakeEntityIdResolver.Uuid(1), FakeEntityIdResolver.Uuid(1), "Asha", "E1", title, DocumentCategory.Aadhaar, null, null,
            daysToExpiry, false, "f.pdf", "application/pdf", 1, status, null, DateTimeOffset.UnixEpoch, null, null, null, true, default!);

        var result = AssistantAnswers.Documents([Doc("Degree", DocumentStatus.Verified, null), Doc("Passport", DocumentStatus.Verified, 12),
            Doc("PAN card", DocumentStatus.Rejected, null), Doc("Visa", DocumentStatus.Submitted, null)]);

        result.Reply.Should().Be("Your documents: 4. Needing attention: 2.");
        result.Facts.Select(f => f.Value).Should().Equal("Rejected, upload it again", "Expires in 12 days", "Checked", "Waiting for HR to check");
    }
}
