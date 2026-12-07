using FluentAssertions;
using Moq;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Authorization;
using Xunit;

namespace Workora.Application.UnitTests.Features.Notifications;

public class ReminderTests
{
    private const int Company = 3;
    // 7 Dec 2026, 10:00 India time: yesterday is 6 Dec.
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 4, 30, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static readonly DateOnly Yesterday = new(2026, 12, 6);

    [Fact]
    public void Reminders_go_out_from_9_India_time_about_India_days()
    {
        ReminderRules.DueNow(new DateTimeOffset(2026, 12, 7, 3, 29, 0, TimeSpan.Zero)).Should().BeFalse();
        ReminderRules.DueNow(new DateTimeOffset(2026, 12, 7, 3, 30, 0, TimeSpan.Zero)).Should().BeTrue();
        ReminderRules.Today(new DateTimeOffset(2026, 12, 6, 19, 0, 0, TimeSpan.Zero)).Should().Be(Today);
    }

    [Fact]
    public void A_missed_punch_is_a_check_in_without_check_out_or_nothing_on_a_working_day()
    {
        var open = AttendanceRecord.Create(1, Yesterday, Now.AddDays(-1));
        var done = AttendanceRecord.Create(1, Yesterday, Now.AddDays(-1), Now.AddDays(-1).AddHours(8));
        var marked = AttendanceRecord.Create(1, Yesterday, status: AttendanceStatus.Absent);

        ReminderRules.Missed(open, false, true, false, true).Should().Be(MissedPunch.NoCheckOut);
        ReminderRules.Missed(open, false, false, true, true).Should().BeNull();
        ReminderRules.Missed(done, false, false, false, true).Should().BeNull();
        ReminderRules.Missed(marked, false, false, false, true).Should().BeNull();
        ReminderRules.Missed(null, false, false, false, true).Should().Be(MissedPunch.NoRecord);
        ReminderRules.Missed(null, true, false, false, true).Should().BeNull();
        ReminderRules.Missed(null, false, true, false, true).Should().BeNull();
        ReminderRules.Missed(null, false, false, false, false).Should().BeNull();
    }

    [Theory]
    [InlineData(31, null)]
    [InlineData(30, ExpiryStage.Month)]
    [InlineData(8, ExpiryStage.Month)]
    [InlineData(7, ExpiryStage.Week)]
    [InlineData(0, ExpiryStage.Week)]
    [InlineData(-1, ExpiryStage.Expired)]
    [InlineData(-30, ExpiryStage.Expired)]
    [InlineData(-31, null)]
    public void A_document_is_reminded_about_30_days_and_7_days_ahead_and_once_expired(int daysLeft, ExpiryStage? stage)
    {
        ReminderRules.Stage(Today.AddDays(daysLeft), Today).Should().Be(stage);
    }

    [Fact]
    public void A_later_stage_covers_the_earlier_ones_and_a_new_expiry_date_starts_again()
    {
        var expiry = new DateOnly(2027, 1, 5);
        ReminderRules.StageKey(ExpiryStage.Week, expiry).Should().Be("week:2027-01-05");
        ReminderRules.CoveringKeys(ExpiryStage.Month, expiry).Should().Equal("month:2027-01-05", "week:2027-01-05", "expired:2027-01-05");
        ReminderRules.CoveringKeys(ExpiryStage.Expired, expiry).Should().Equal("expired:2027-01-05");
    }

    private sealed class Sender
    {
        public readonly Mock<IReminderRepository> Reminders = new();
        public readonly Mock<ILossOfPayReader> DaysOff = new();
        public readonly Mock<ICompanySettings> Settings = new();
        public readonly Mock<INotifier> Notifier = new();
        public readonly Mock<IUnitOfWork> UnitOfWork = new();
        public readonly List<(NotificationRecipients To, NotificationContent Content)> Sent = new();
        public readonly List<SentReminder> Recorded = new();
        public readonly HashSet<(ReminderKind, int, string)> Before = new();

        public Sender()
        {
            Settings.Setup(s => s.GetAsync(Company, It.IsAny<CompanySetting>(), It.IsAny<CancellationToken>())).ReturnsAsync(1m);
            Notifier.Setup(n => n.NotifyAsync(It.IsAny<NotificationRecipients>(), It.IsAny<NotificationContent>(), It.IsAny<CancellationToken>()))
                .Callback<NotificationRecipients, NotificationContent, CancellationToken>((to, c, _) => Sent.Add((to, c))).Returns(Task.CompletedTask);
            Reminders.Setup(r => r.AddAsync(It.IsAny<SentReminder>(), It.IsAny<CancellationToken>()))
                .Callback<SentReminder, CancellationToken>((r, _) => Recorded.Add(r)).ReturnsAsync((SentReminder r, CancellationToken _) => r);
            Reminders.Setup(r => r.GetSentAsync(Company, It.IsAny<ReminderKind>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int _, ReminderKind kind, IReadOnlyCollection<string> keys, CancellationToken _) =>
                    Before.Where(b => b.Item1 == kind && keys.Contains(b.Item3)).Select(b => (b.Item2, b.Item3)).ToHashSet());
            Reminders.Setup(r => r.GetOnLeaveAsync(Company, Yesterday, It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<int> { 4 });
            Reminders.Setup(r => r.GetOpenCorrectionsAsync(Company, Yesterday, It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<int> { 5 });
            Reminders.Setup(r => r.GetExpiringDocumentsAsync(Company, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), Today, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Document>());
            DaysOff.Setup(d => d.DaysOffAsync(Company, It.IsAny<IEnumerable<(Employee, DateOnly)>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HashSet<(int, DateOnly)> { (6, Yesterday) });
        }

        public ReminderSender Build() => new(Reminders.Object, DaysOff.Object, Settings.Object, Notifier.Object, UnitOfWork.Object);
    }

    private static Employee Person(int id)
    {
        var e = Employee.Create(Company, "E" + id, "P" + id, "K", EmailAddress.Create($"p{id}@example.test"), null, "NID" + id,
            new DateOnly(1990, 5, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 15), 1, 1, 1, null, null);
        e.Id = id;
        return e;
    }

    private static Document Doc(int id, int? employeeId, int daysLeft, string title = "Passport")
    {
        var d = Document.Create(Company, employeeId, title, DocumentCategory.Other, null, Today.AddDays(daysLeft), false, "k", "f.pdf", "application/pdf", 10, "HR",
            true, Now);
        d.Id = id;
        return d;
    }

    [Fact]
    public async Task Each_missed_punch_of_yesterday_is_sent_once()
    {
        var s = new Sender();
        // 1 checked in only, 2 checked out, 3 nothing, 4 on leave, 5 asked for a correction, 6 day off, 7 already reminded.
        s.Reminders.Setup(r => r.GetEmployedOnAsync(Company, Yesterday, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(1, 7).Select(Person).ToList());
        s.Reminders.Setup(r => r.GetAttendanceOnAsync(Company, Yesterday, It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            AttendanceRecord.Create(1, Yesterday, Now.AddDays(-1)),
            AttendanceRecord.Create(2, Yesterday, Now.AddDays(-1), Now.AddDays(-1).AddHours(8)),
            AttendanceRecord.Create(5, Yesterday, Now.AddDays(-1)),
        });
        s.Before.Add((ReminderKind.MissedPunch, 7, "2026-12-06"));

        var run = await s.Build().SendDueAsync(Company, Now);

        run.Should().Be(new ReminderRunDto(2, 0, 0));
        s.Sent.Select(x => (x.To.EmployeeIds.Single(), x.Content.Title)).Should().Equal((1, "Check-out missing"), (3, "No attendance recorded"));
        s.Sent.Should().OnlyContain(x => x.To.IncludeActor && x.Content.Message.Contains("06 Dec 2026"));
        s.Recorded.Select(r => (r.Kind, r.SubjectId, r.Key)).Should().Equal((ReminderKind.MissedPunch, 1, "2026-12-06"), (ReminderKind.MissedPunch, 3, "2026-12-06"));
        s.UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Nobody_is_told_of_no_attendance_when_the_company_recorded_none_or_the_setting_is_off()
    {
        var s = new Sender();
        s.Reminders.Setup(r => r.GetEmployedOnAsync(Company, Yesterday, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Person(3) });
        s.Reminders.Setup(r => r.GetAttendanceOnAsync(Company, Yesterday, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<AttendanceRecord>());
        (await s.Build().SendDueAsync(Company, Now)).MissedPunches.Should().Be(0);

        s.Settings.Setup(x => x.GetAsync(Company, CompanySettingCatalog.MissedPunchReminders, It.IsAny<CancellationToken>())).ReturnsAsync(0m);
        (await s.Build().SendDueAsync(Company, Now)).MissedPunches.Should().Be(0);
        s.Reminders.Verify(r => r.GetEmployedOnAsync(It.IsAny<int>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        s.UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Documents_are_reminded_at_each_new_stage_and_HR_gets_one_summary()
    {
        var s = new Sender();
        s.Reminders.Setup(r => r.GetEmployedOnAsync(Company, Yesterday, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Employee>());
        s.Reminders.Setup(r => r.GetExpiringDocumentsAsync(Company, Today.AddDays(-30), Today.AddDays(30), Today, It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            Doc(10, 1, 20), Doc(11, 1, 5, "Visa"), Doc(12, null, 0, "Trade licence"), Doc(13, 2, -3, "Driving licence"), Doc(14, 2, 6, "Insurance"), Doc(15, 2, 25, "PUC"),
        });
        s.Before.Add((ReminderKind.DocumentExpiry, 14, "week:" + Today.AddDays(6).ToString("yyyy-MM-dd")));
        s.Before.Add((ReminderKind.DocumentExpiry, 15, "week:" + Today.AddDays(25).ToString("yyyy-MM-dd")));

        var run = await s.Build().SendDueAsync(Company, Now);

        run.Should().Be(new ReminderRunDto(0, 4, 1));
        s.Sent.Where(x => x.To.Permission == null).Select(x => (x.To.EmployeeIds.Single(), x.Content.Title, x.Content.Message)).Should().Equal(
            (1, "Document expiring", "Your document \"Passport\" expires on 27 Dec 2026. Upload the renewed one on My documents."),
            (1, "Document expiring", "Your document \"Visa\" expires on 12 Dec 2026. Upload the renewed one on My documents."),
            (2, "Document expired", "Your document \"Driving licence\" expired on 04 Dec 2026. Upload the renewed one on My documents."));
        var summary = s.Sent.Single(x => x.To.Permission != null);
        summary.To.Permission.Should().Be(PolicyNames.Documents.Manage);
        summary.To.CompanyId.Should().Be(Company);
        summary.Content.Message.Should().Be("5 document(s) expire within 30 days and 1 expired in the last 30 days.");
        summary.Content.ActionUrl.Should().Be("/app/documents?expiry=1");
        s.Recorded.Select(r => (r.SubjectId, r.Key)).Should().Equal((10, "month:2026-12-27"), (11, "week:2026-12-12"), (12, "week:2026-12-07"),
            (13, "expired:2026-12-04"), (0, "2026-12-07"));
    }

    [Fact]
    public async Task No_summary_when_nothing_new_and_only_one_a_day()
    {
        var s = new Sender();
        s.Reminders.Setup(r => r.GetEmployedOnAsync(Company, Yesterday, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Employee>());
        s.Reminders.Setup(r => r.GetExpiringDocumentsAsync(Company, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), Today, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Doc(10, 1, 20), Doc(11, 1, 3) });
        s.Before.Add((ReminderKind.DocumentExpiry, 10, "month:2026-12-27"));
        s.Before.Add((ReminderKind.DocumentExpirySummary, 0, "2026-12-07"));

        var run = await s.Build().SendDueAsync(Company, Now);

        run.Should().Be(new ReminderRunDto(0, 1, 0));
        s.Sent.Should().ContainSingle().Which.To.EmployeeIds.Should().Equal(1);
    }
}
