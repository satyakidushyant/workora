using FluentValidation;
using Workora.Application.Features.SystemSettings.Common;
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
            .LessThanOrEqualTo(CompanySettingCatalog.LoanMaxAmount.Max)
            .WithMessage(string.Format(LoanMessages.MostYouCanAskForFormat, CompanySettingCatalog.Amount(CompanySettingCatalog.LoanMaxAmount.Max)));
        RuleFor(x => x.TenureMonths).InclusiveBetween(1, (int)CompanySettingCatalog.LoanMaxTenure.Max)
            .WithMessage(string.Format(LoanMessages.RepayOverMonthsFormat, (int)CompanySettingCatalog.LoanMaxTenure.Max));
        RuleFor(x => x.Reason).NotEmpty().WithMessage(LoanMessages.SayWhatLoanIsFor).MaximumLength(500);
    }
}
