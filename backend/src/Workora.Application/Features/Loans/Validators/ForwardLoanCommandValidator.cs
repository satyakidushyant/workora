using FluentValidation;
using Workora.Application.Features.Loans.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Loans.Validators;

/// <summary>Validates <see cref="ForwardLoanCommand"/>.</summary>
public class ForwardLoanCommandValidator : AbstractValidator<ForwardLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ForwardLoanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(500).WithMessage(LoanMessages.NoteTooLong);
    }
}
