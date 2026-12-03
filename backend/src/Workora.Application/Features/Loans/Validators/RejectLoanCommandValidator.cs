using FluentValidation;
using Workora.Application.Features.Loans.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Loans.Validators;

/// <summary>Validates <see cref="RejectLoanCommand"/>.</summary>
public class RejectLoanCommandValidator : AbstractValidator<RejectLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public RejectLoanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(LoanMessages.GiveReason).MaximumLength(500);
    }
}
