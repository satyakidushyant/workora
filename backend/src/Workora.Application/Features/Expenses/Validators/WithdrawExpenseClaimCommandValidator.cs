using FluentValidation;
using Workora.Application.Features.Expenses.Commands;

namespace Workora.Application.Features.Expenses.Validators;

/// <summary>Validator for <see cref="WithdrawExpenseClaimCommand"/>.</summary>
public sealed class WithdrawExpenseClaimCommandValidator : AbstractValidator<WithdrawExpenseClaimCommand>
{
    /// <summary>Initializes the validation rules.</summary>
    public WithdrawExpenseClaimCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
