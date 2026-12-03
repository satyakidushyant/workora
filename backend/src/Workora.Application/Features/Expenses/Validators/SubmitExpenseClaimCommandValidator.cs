using FluentValidation;
using MediatR;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.Common;

namespace Workora.Application.Features.Expenses.Validators;

/// <summary>Validates <see cref="SubmitExpenseClaimCommand"/>.</summary>
public class SubmitExpenseClaimCommandValidator : AbstractValidator<SubmitExpenseClaimCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public SubmitExpenseClaimCommandValidator()
    {
        RuleFor(x => x.Category).IsInEnum().WithMessage("Choose a category.");
        RuleFor(x => x.ExpenseDate).NotEmpty().WithMessage("Enter the date of the expense.")
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5))).WithMessage("The date cannot be in the future.")
            .Must(d => d >= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-365))).WithMessage("Claims must be made within a year.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Enter the amount.")
            .LessThanOrEqualTo(ExpenseLimits.MaxAmount).WithMessage("A single claim can be at most 5,00,000.");
        RuleFor(x => x.MerchantName).MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().WithMessage("Say what it was for.").MaximumLength(500);
        When(x => x.Receipt != null, () =>
        {
            RuleFor(x => x.Receipt!.Length).GreaterThan(0).WithMessage("The receipt file is empty.")
                .LessThanOrEqualTo(ExpenseLimits.MaxReceiptBytes).WithMessage("The receipt can be at most 5 MB.")
                .OverridePropertyName("Receipt");
            RuleFor(x => x.Receipt!.FileName)
                .Must(n => ExpenseLimits.ReceiptTypes.ContainsKey(Path.GetExtension(n).ToLowerInvariant()))
                .WithMessage("Attach a PDF, JPG, PNG or WEBP file.")
                .OverridePropertyName("Receipt");
        });
    }
}
