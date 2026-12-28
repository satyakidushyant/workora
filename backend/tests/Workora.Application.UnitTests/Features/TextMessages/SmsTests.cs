using FluentAssertions;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.TextMessages.Commands;
using Workora.Application.Features.TextMessages.Common;
using Workora.Application.Features.TextMessages.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Xunit;

namespace Workora.Application.UnitTests.Features.TextMessages;

public class SmsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 6, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("9876543210", "+919876543210")]
    [InlineData("09876543210", "+919876543210")]
    [InlineData("+91 98765 43210", "+919876543210")]
    [InlineData("91-98765-43210", "+919876543210")]
    [InlineData("0044 7700 900123", "+447700900123")]
    [InlineData("+44 (7700) 900.123", "+447700900123")]
    public void Mobile_numbers_are_put_in_international_form(string raw, string expected) => SmsText.Number(raw).Should().Be(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("98765x43210")]
    [InlineData("+0123456789")]
    [InlineData("+1234567890123456")]
    [InlineData("44 7700 900123")]
    public void Unusable_numbers_are_refused(string? raw) => SmsText.Number(raw).Should().BeNull();

    [Fact]
    public void A_text_starts_with_the_company_and_is_cut_to_two_parts()
    {
        SmsText.Compose("Acme", "Payslip ready", "Your payslip\nfor November   is ready.").Should().Be("Acme: Payslip ready. Your payslip for November is ready.");
        SmsText.Compose("Acme", "Approved!", "Done.").Should().Be("Acme: Approved! Done.");

        var long_ = SmsText.Compose("Acme", "Leave not approved", new string('x', 400));
        long_.Length.Should().Be(SmsLimits.BodyMaxLength);
        long_.Should().EndWith("…");
    }

    [Fact]
    public void Numbers_are_masked_in_logs() => SmsText.Masked("+919876543210").Should().Be("•••••••••3210");

    [Fact]
    public void A_text_is_tried_again_later_then_given_up_and_can_be_sent_again()
    {
        var sms = OutboundSms.Queue(3, SmsKind.Notification, "+919876543210", "Asha", "Leave approved", "Acme: Leave approved.", Now);
        sms.Status.Should().Be(SmsStatus.Pending);
        sms.CanRetry.Should().BeFalse();

        sms.MarkAttemptFailed("busy", Now);
        sms.NextAttemptAt.Should().Be(Now.AddMinutes(1));
        sms.Status.Should().Be(SmsStatus.Pending);
        for (var i = 1; i < SmsLimits.MaxAttempts; i++) sms.MarkAttemptFailed("busy", Now);
        sms.Status.Should().Be(SmsStatus.Failed);
        sms.CanRetry.Should().BeTrue();

        sms.Retry(Now).Should().BeTrue();
        sms.Attempts.Should().Be(0);
        sms.MarkSent(Now);
        sms.Status.Should().Be(SmsStatus.Sent);
        sms.Body.Should().BeEmpty();
        sms.Retry(Now).Should().BeFalse();
    }

    [Fact]
    public void Decisions_on_an_employees_own_requests_and_their_pay_are_texted_and_requests_to_approvers_are_not()
    {
        var day = new DateOnly(2026, 12, 1);
        NotificationTexts.LeaveApproved("Casual", day, day, final: true).Text.Should().BeTrue();
        NotificationTexts.LeaveApproved("Casual", day, day, final: false).Text.Should().BeFalse();
        NotificationTexts.LeaveRejected("Casual", day, day, "Busy week").Text.Should().BeTrue();
        NotificationTexts.PayslipReady(11, 2026).Text.Should().BeTrue();
        NotificationTexts.ExpenseRejected(100m, day, "No bill").Text.Should().BeTrue();
        NotificationTexts.SalaryRevised(50_000m, day).Text.Should().BeTrue();
        NotificationTexts.CorrectionApproved(day).Text.Should().BeTrue();
        NotificationTexts.ShiftSwapRejected(day, null).Text.Should().BeTrue();
        NotificationTexts.EncashmentApproved("2", "Earned").Text.Should().BeTrue();
        NotificationTexts.LeaveApplied("Asha", "Casual", day, day, 1m).Text.Should().BeFalse();
        NotificationTexts.TaskAssigned("Mona", "Report", day, Guid.NewGuid()).Text.Should().BeFalse();
    }

    [Fact]
    public void A_test_text_needs_a_usable_number()
    {
        var v = new SendTestSmsCommandValidator();
        v.Validate(new SendTestSmsCommand("")).IsValid.Should().BeFalse();
        v.Validate(new SendTestSmsCommand("12345")).IsValid.Should().BeFalse();
        v.Validate(new SendTestSmsCommand("98765 43210")).IsValid.Should().BeTrue();
    }
}
