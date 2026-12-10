using FluentValidation;
using Workora.Application.Features.Loans.Commands;

namespace Workora.Application.Features.Loans.Validators;

/// <summary>Validator for <see cref="WithdrawLoanCommand"/>.</summary>
public sealed class WithdrawLoanCommandValidator : AbstractValidator<WithdrawLoanCommand>
{
    /// <summary>Initializes the validation rules.</summary>
    public WithdrawLoanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
