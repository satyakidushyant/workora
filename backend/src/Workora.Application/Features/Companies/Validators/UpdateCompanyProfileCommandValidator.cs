using FluentValidation;
using Workora.Application.Features.Companies.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Companies.Validators;

/// <summary>
/// Validator for <see cref="UpdateCompanyProfileCommand"/>.
/// </summary>
public class UpdateCompanyProfileCommandValidator : AbstractValidator<UpdateCompanyProfileCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="UpdateCompanyProfileCommand"/>.
    /// </summary>
    public UpdateCompanyProfileCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(CompanyMessages.CompanyNameIsRequired)
            .MaximumLength(200).WithMessage(CompanyMessages.CompanyNameMustNotExceed200);

        RuleFor(x => x.FiscalYearStartMonth)
            .InclusiveBetween(1, 12).WithMessage(CompanyMessages.FiscalYearStartMonthMustBe);

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage(CompanyMessages.CurrencyIsRequired)
            .MaximumLength(10).WithMessage(CompanyMessages.CurrencyCodeMustNotExceed10);

        RuleFor(x => x.Email)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage(CompanyMessages.InvalidEmailFormat);
    }
}
