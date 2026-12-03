using FluentValidation;
using Workora.Application.Features.Expenses.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Expenses.Validators;

/// <summary>Validates <see cref="ReviewExpenseClaimCommand"/>.</summary>
public class ReviewExpenseClaimCommandValidator : AbstractValidator<ReviewExpenseClaimCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ReviewExpenseClaimCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Action == ExpenseReviewAction.Reject).WithMessage(ExpenseMessages.GiveReason);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
