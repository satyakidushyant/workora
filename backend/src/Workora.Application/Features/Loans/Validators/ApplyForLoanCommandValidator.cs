using FluentValidation;
using Workora.Application.Features.Loans.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Loans.Validators;

/// <summary>Validates <see cref="ApplyForLoanCommand"/>.</summary>
public class ApplyForLoanCommandValidator : AbstractValidator<ApplyForLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ApplyForLoanCommandValidator()
    {
        RuleFor(x => x.LoanType).IsInEnum().WithMessage(LoanMessages.ChooseLoanType);
        RuleFor(x => x.PrincipalAmount).GreaterThan(0).WithMessage(LoanMessages.EnterAmountYouNeed)
            .LessThanOrEqualTo(LoanLimits.MaxPrincipal).WithMessage(LoanMessages.MostYouCanAskForIs);
        RuleFor(x => x.TenureMonths).InclusiveBetween(1, LoanLimits.MaxTenureMonths).WithMessage(LoanMessages.RepayOver1To60Months);
        RuleFor(x => x.Reason).NotEmpty().WithMessage(LoanMessages.SayWhatLoanIsFor).MaximumLength(500);
    }
}
