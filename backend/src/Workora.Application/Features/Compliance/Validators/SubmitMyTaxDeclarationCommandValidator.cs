using FluentValidation;
using Workora.Application.Features.Compliance.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Compliance.Validators;

/// <summary>
/// Validates <see cref="SubmitMyTaxDeclarationCommand"/>.
/// </summary>
public class SubmitMyTaxDeclarationCommandValidator : AbstractValidator<SubmitMyTaxDeclarationCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public SubmitMyTaxDeclarationCommandValidator()
    {
        RuleFor(x => x.FinancialYearStart).InclusiveBetween(2000, 2100).WithMessage(ComplianceMessages.ChooseFinancialYear);
        RuleFor(x => x.Regime).IsInEnum().WithMessage(ComplianceMessages.ChooseTaxRegime);
        RuleFor(x => x.Section80C).InclusiveBetween(0, TaxDeclarationLimits.Section80C)
            .WithMessage(ComplianceMessages.Section80CCanBeFrom0);
        RuleFor(x => x.Section80D).InclusiveBetween(0, TaxDeclarationLimits.Section80D)
            .WithMessage(ComplianceMessages.Section80DCanBeFrom0);
        RuleFor(x => x.HomeLoanInterest).InclusiveBetween(0, TaxDeclarationLimits.HomeLoanInterest)
            .WithMessage(ComplianceMessages.HomeLoanInterestCanBeFrom);
        RuleFor(x => x.RentPaidAnnual).InclusiveBetween(0, TaxDeclarationLimits.Other)
            .WithMessage(ComplianceMessages.EnterRentYouPayInYear);
        RuleFor(x => x.OtherDeductions).InclusiveBetween(0, TaxDeclarationLimits.Other)
            .WithMessage(ComplianceMessages.EnterValidAmount);
        RuleFor(x => x.RentCity).IsInEnum().WithMessage(ComplianceMessages.ChooseRentCity);
        RuleFor(x => x.PreviousEmployerIncome).InclusiveBetween(0, TaxDeclarationLimits.PreviousEmployer)
            .WithMessage(ComplianceMessages.EnterValidAmount);
        RuleFor(x => x.PreviousEmployerTax).GreaterThanOrEqualTo(0).WithMessage(ComplianceMessages.EnterValidAmount)
            .LessThanOrEqualTo(x => x.PreviousEmployerIncome).WithMessage(ComplianceMessages.EarlierTaxAboveIncome);
    }
}
