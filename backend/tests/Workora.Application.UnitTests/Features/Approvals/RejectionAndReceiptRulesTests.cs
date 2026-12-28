using FluentAssertions;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Validators;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.Validators;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Approvals;

/// <summary>A rejection always carries a comment (FR-APPR.2) and an expense claim always carries its receipt (FR-26.1).</summary>
public class RejectionAndReceiptRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejecting_leave_without_a_comment_is_refused(string? comment)
    {
        var result = new RejectLeaveCommandValidator().Validate(new RejectLeaveCommand(FakeEntityIdResolver.Uuid(5), comment));

        result.Errors.Should().ContainSingle(e => e.PropertyName == "Comments" && e.ErrorMessage == LeaveMessages.GiveRejectionReason);
    }

    [Fact]
    public void Rejecting_leave_with_a_comment_is_accepted() =>
        new RejectLeaveCommandValidator().Validate(new RejectLeaveCommand(FakeEntityIdResolver.Uuid(5), "Team is short that week")).IsValid.Should().BeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Rejecting_a_correction_without_a_comment_is_refused(string? remarks)
    {
        var result = new RejectAttendanceCorrectionCommandValidator().Validate(new RejectAttendanceCorrectionCommand(FakeEntityIdResolver.Uuid(7), remarks));

        result.Errors.Should().ContainSingle(e => e.PropertyName == "Remarks" && e.ErrorMessage == AttendanceMessages.GiveRejectionReason);
    }

    [Fact]
    public void Rejecting_a_correction_with_a_comment_is_accepted() =>
        new RejectAttendanceCorrectionCommandValidator().Validate(new RejectAttendanceCorrectionCommand(FakeEntityIdResolver.Uuid(7), "No proof")).IsValid.Should().BeTrue();

    private static SubmitExpenseClaimCommand Claim(UploadedFile? receipt) =>
        new(ExpenseCategory.Travel, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)), 450, "City Cabs", "Client visit", receipt);

    [Fact]
    public void An_expense_claim_without_a_receipt_is_refused()
    {
        var result = new SubmitExpenseClaimCommandValidator().Validate(Claim(null));

        result.Errors.Should().ContainSingle(e => e.PropertyName == "Receipt" && e.ErrorMessage == ExpenseMessages.AttachReceipt);
    }

    [Fact]
    public void An_expense_claim_with_a_receipt_is_accepted() =>
        new SubmitExpenseClaimCommandValidator().Validate(Claim(new UploadedFile(new MemoryStream(new byte[] { 1 }), "cab.pdf", "application/pdf", 1)))
            .IsValid.Should().BeTrue();
}
