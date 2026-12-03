using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.Common;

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
        RuleFor(x => x.FinancialYearStart).InclusiveBetween(2000, 2100).WithMessage("Choose a financial year.");
        RuleFor(x => x.Regime).IsInEnum().WithMessage("Choose a tax regime.");
        RuleFor(x => x.Section80C).InclusiveBetween(0, TaxDeclarationLimits.Section80C)
            .WithMessage("Section 80C can be from 0 to 1,50,000.");
        RuleFor(x => x.Section80D).InclusiveBetween(0, TaxDeclarationLimits.Section80D)
            .WithMessage("Section 80D can be from 0 to 1,00,000.");
        RuleFor(x => x.HomeLoanInterest).InclusiveBetween(0, TaxDeclarationLimits.HomeLoanInterest)
            .WithMessage("Home loan interest can be from 0 to 2,00,000.");
        RuleFor(x => x.RentPaidAnnual).InclusiveBetween(0, TaxDeclarationLimits.Other)
            .WithMessage("Enter the rent you pay in the year.");
        RuleFor(x => x.OtherDeductions).InclusiveBetween(0, TaxDeclarationLimits.Other)
            .WithMessage("Enter a valid amount.");
    }
}
