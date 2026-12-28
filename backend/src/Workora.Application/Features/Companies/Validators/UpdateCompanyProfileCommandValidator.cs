using FluentValidation;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Payroll.Common;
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

        // Indian formats: CIN and PAN only for a rupee company (others keep their own registration and tax id).
        RuleFor(x => x.RegistrationNumber).Must(v => CompanyStatutoryIds.IsCin(CompanyStatutoryIds.Normalize(v)))
            .When(x => x.IsIndian).WithMessage(CompanyMessages.CinFormat);
        RuleFor(x => x.TaxId).Must(v => CompanyStatutoryIds.IsPan(CompanyStatutoryIds.Normalize(v)))
            .When(x => x.IsIndian).WithMessage(CompanyMessages.PanFormat);
        RuleFor(x => x.Tan).Must(v => CompanyStatutoryIds.IsTan(CompanyStatutoryIds.Normalize(v))).WithMessage(CompanyMessages.TanFormat);
        RuleFor(x => x.Gstin).Must(v => CompanyStatutoryIds.IsGstin(CompanyStatutoryIds.Normalize(v))).WithMessage(CompanyMessages.GstinFormat);
        RuleFor(x => x.Gstin)
            .Must((x, v) => CompanyStatutoryIds.GstinMatchesPan(CompanyStatutoryIds.Normalize(v), CompanyStatutoryIds.Normalize(x.TaxId)))
            .When(x => x.IsIndian).WithMessage(CompanyMessages.GstinPanMismatch);
        RuleFor(x => x.Gstin)
            .Must((x, v) => CompanyStatutoryIds.GstinMatchesState(CompanyStatutoryIds.Normalize(v), CompanyStatutoryIds.Normalize(x.StateCode)))
            .WithMessage(x => string.Format(CompanyMessages.GstinStateMismatchFormat,
                ProfessionalTax.States.GetValueOrDefault(CompanyStatutoryIds.Normalize(x.StateCode) ?? string.Empty),
                CompanyStatutoryIds.GstStateCodes.GetValueOrDefault(CompanyStatutoryIds.Normalize(x.StateCode) ?? string.Empty)));
        RuleFor(x => x.PfEstablishmentCode).Must(v => CompanyStatutoryIds.IsPfCode(CompanyStatutoryIds.NormalizeCode(v))).WithMessage(CompanyMessages.PfCodeFormat);
        RuleFor(x => x.EsicEmployerCode).Must(v => CompanyStatutoryIds.IsEsicCode(CompanyStatutoryIds.Normalize(v))).WithMessage(CompanyMessages.EsicCodeFormat);
        RuleFor(x => x.PtRegistrationNumber).Must(v => CompanyStatutoryIds.IsPtNumber(CompanyStatutoryIds.NormalizeCode(v))).WithMessage(CompanyMessages.PtNumberFormat);
        RuleFor(x => x.StateCode).Must(v => CompanyStatutoryIds.IsState(CompanyStatutoryIds.Normalize(v))).WithMessage(CompanyMessages.UnknownState);
        RuleFor(x => x.TaxSignatoryName).MaximumLength(150).WithMessage(CompanyMessages.SignatoryNameTooLong);
        RuleFor(x => x.TaxSignatoryDesignation).MaximumLength(100).WithMessage(CompanyMessages.SignatoryDesignationTooLong);
        // The certificate names the signatory with their designation, so one is no use without the other.
        RuleFor(x => x.TaxSignatoryName).NotEmpty().When(x => !string.IsNullOrWhiteSpace(x.TaxSignatoryDesignation)).WithMessage(CompanyMessages.SignatoryNameRequired);
        RuleFor(x => x.TaxSignatoryDesignation).NotEmpty().When(x => !string.IsNullOrWhiteSpace(x.TaxSignatoryName)).WithMessage(CompanyMessages.SignatoryDesignationRequired);
    }
}
