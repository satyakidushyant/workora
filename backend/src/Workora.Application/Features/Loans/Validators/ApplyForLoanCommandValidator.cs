using FluentValidation;
using MediatR;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.Common;

namespace Workora.Application.Features.Loans.Validators;

/// <summary>Validates <see cref="ApplyForLoanCommand"/>.</summary>
public class ApplyForLoanCommandValidator : AbstractValidator<ApplyForLoanCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ApplyForLoanCommandValidator()
    {
        RuleFor(x => x.LoanType).IsInEnum().WithMessage("Choose a loan type.");
        RuleFor(x => x.PrincipalAmount).GreaterThan(0).WithMessage("Enter the amount you need.")
            .LessThanOrEqualTo(LoanLimits.MaxPrincipal).WithMessage("The most you can ask for is 10,00,000.");
        RuleFor(x => x.TenureMonths).InclusiveBetween(1, LoanLimits.MaxTenureMonths).WithMessage("Repay over 1 to 60 months.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Say what the loan is for.").MaximumLength(500);
    }
}
