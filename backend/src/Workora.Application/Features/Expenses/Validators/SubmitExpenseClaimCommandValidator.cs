using FluentValidation;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Application.Features.Expenses.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Expenses.Validators;

/// <summary>Validates <see cref="SubmitExpenseClaimCommand"/>.</summary>
public class SubmitExpenseClaimCommandValidator : AbstractValidator<SubmitExpenseClaimCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public SubmitExpenseClaimCommandValidator()
    {
        RuleFor(x => x.Category).IsInEnum().WithMessage(ExpenseMessages.ChooseCategory);
        RuleFor(x => x.ExpenseDate).NotEmpty().WithMessage(ExpenseMessages.EnterDateOfExpense)
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5))).WithMessage(ExpenseMessages.DateCannotBeInFuture)
            .Must(d => d >= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-365))).WithMessage(ExpenseMessages.ClaimsMustBeMadeWithinYear);
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage(ExpenseMessages.EnterAmount)
            .LessThanOrEqualTo(CompanySettingCatalog.ExpenseMaxClaim.Max)
            .WithMessage(string.Format(ExpenseMessages.SingleClaimCanBeAtMostFormat, CompanySettingCatalog.Amount(CompanySettingCatalog.ExpenseMaxClaim.Max)));
        RuleFor(x => x.MerchantName).MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().WithMessage(ExpenseMessages.SayWhatItWasFor).MaximumLength(500);
        // FR-26.1: every claim carries its receipt.
        RuleFor(x => x.Receipt).NotNull().WithMessage(ExpenseMessages.AttachReceipt);
        When(x => x.Receipt != null, () =>
        {
            RuleFor(x => x.Receipt!.Length).GreaterThan(0).WithMessage(ExpenseMessages.ReceiptFileIsEmpty)
                .LessThanOrEqualTo(ExpenseLimits.MaxReceiptBytes).WithMessage(ExpenseMessages.ReceiptCanBeAtMost5)
                .OverridePropertyName("Receipt");
            RuleFor(x => x.Receipt!.FileName)
                .Must(n => ExpenseLimits.ReceiptTypes.ContainsKey(Path.GetExtension(n).ToLowerInvariant()))
                .WithMessage(ExpenseMessages.AttachPDFJPGPNGOrWEBP)
                .OverridePropertyName("Receipt");
        });
    }
}
