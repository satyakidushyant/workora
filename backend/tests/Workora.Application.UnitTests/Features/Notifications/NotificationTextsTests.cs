using FluentAssertions;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Xunit;

namespace Workora.Application.UnitTests.Features.Notifications;

public class NotificationTextsTests
{
    private static readonly DateOnly Start = new(2026, 12, 14);
    private static readonly DateOnly End = new(2026, 12, 16);

    [Fact]
    public void Leave_applied_names_the_employee_type_dates_and_days_and_links_to_approvals()
    {
        var content = NotificationTexts.LeaveApplied("Asha Rao", "Casual Leave", Start, End, 2.5m);

        content.Message.Should().Be("Asha Rao asked for Casual Leave from 14 Dec 2026 to 16 Dec 2026 (2.5 days).");
        content.Type.Should().Be(NotificationType.Info);
        content.ActionUrl.Should().Be(NotificationLimits.LeaveApprovalsUrl);
    }

    [Fact]
    public void Leave_approval_tells_a_final_approval_apart_from_the_manager_stage()
    {
        NotificationTexts.LeaveApproved("Casual Leave", Start, End, final: true).Type.Should().Be(NotificationType.Success);
        var stage = NotificationTexts.LeaveApproved(null, Start, End, final: false);
        stage.Type.Should().Be(NotificationType.Info);
        stage.Message.Should().Be("Your leave from 14 Dec 2026 to 16 Dec 2026 was approved by your manager and is now with HR.");
    }

    [Fact]
    public void Leave_rejection_carries_the_reason_when_there_is_one()
    {
        NotificationTexts.LeaveRejected("Sick Leave", Start, End, "  Team offsite  ").Message
            .Should().Be("Your Sick Leave from 14 Dec 2026 to 16 Dec 2026 was not approved: Team offsite");
        NotificationTexts.LeaveRejected("Sick Leave", Start, End, " ").Message
            .Should().Be("Your Sick Leave from 14 Dec 2026 to 16 Dec 2026 was not approved.");
    }

    [Fact]
    public void Payslip_and_expense_texts_write_the_month_and_amount()
    {
        NotificationTexts.PayslipReady(11, 2026).Message.Should().Contain("November 2026");
        NotificationTexts.ExpenseApproved(12345.5m, Start).Message.Should().Be(
            "Your claim of \u20b912,345.50 for 14 Dec 2026 was approved and will be paid with your salary.");
        NotificationTexts.ExpenseRejected(100m, Start, "No receipt").Type.Should().Be(NotificationType.Warning);
    }

    [Fact]
    public void Task_and_ticket_texts_link_to_the_item()
    {
        var id = Guid.NewGuid();
        NotificationTexts.TaskAssigned("Ravi Kumar", "Send the report", Start, id).ActionUrl.Should().Be($"/app/tasks/{id}");
        NotificationTexts.TicketAssigned("HD-0007", "Laptop is slow", id).ActionUrl.Should().Be($"/app/helpdesk/{id}");
        NotificationTexts.TicketResolved("HD-0007", "Laptop is slow").ActionUrl.Should().Be(NotificationLimits.MyTicketsUrl);
    }

    [Fact]
    public void A_notification_cuts_text_that_would_not_fit_and_drops_an_overlong_link()
    {
        var at = new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero);
        var n = Notification.Create(1, new string('t', 300), new string('m', 2000), NotificationType.Info, "/" + new string('x', 600), at);

        n.Title.Length.Should().Be(NotificationLimits.TitleMaxLength);
        n.Message.Length.Should().Be(NotificationLimits.MessageMaxLength);
        n.Message.Should().EndWith("\u2026");
        n.ActionUrl.Should().BeNull();
        n.CreatedAt.Should().Be(at);
    }

    [Fact]
    public void Reading_a_notification_twice_keeps_the_first_time()
    {
        var first = new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero);
        var n = Notification.Create(1, "Title", "Message", NotificationType.Info, null, first);

        n.MarkAsRead(first.AddMinutes(1));
        n.MarkAsRead(first.AddMinutes(5));

        n.IsRead.Should().BeTrue();
        n.ReadAt.Should().Be(first.AddMinutes(1));
    }
}
