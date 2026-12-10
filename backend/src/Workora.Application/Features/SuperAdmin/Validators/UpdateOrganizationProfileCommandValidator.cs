using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="UpdateOrganizationProfileCommand"/>.
/// </summary>
public class UpdateOrganizationProfileCommandValidator : AbstractValidator<UpdateOrganizationProfileCommand>
{
    /// <summary>
    /// Initializes the validation rules.
    /// </summary>
    public UpdateOrganizationProfileCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(PlatformMessages.OrganizationNameIsRequired)
            .MaximumLength(OrganizationLimits.NameMaxLength).WithMessage(PlatformMessages.OrganizationNameTooLong);
        RuleFor(x => x.LegalName)
            .MaximumLength(OrganizationLimits.LegalNameMaxLength).WithMessage(PlatformMessages.LegalNameTooLong);
        RuleFor(x => x.PrimaryEmail)
            .NotEmpty().WithMessage(PlatformMessages.PrimaryEmailRequired)
            .EmailAddress().WithMessage(PlatformMessages.PrimaryEmailInvalid)
            .MaximumLength(OrganizationLimits.EmailMaxLength).WithMessage(PlatformMessages.PrimaryEmailInvalid);
        RuleFor(x => x.Phone)
            .MaximumLength(OrganizationLimits.PhoneMaxLength).WithMessage(PlatformMessages.PhoneTooLong);
        RuleFor(x => x.CountryCode)
            .NotEmpty().WithMessage(PlatformMessages.CountryCodeInvalid)
            .Matches(OrganizationLimits.CountryCodePattern).WithMessage(PlatformMessages.CountryCodeInvalid);
        RuleFor(x => x.TimeZone)
            .NotEmpty().WithMessage(PlatformMessages.TimeZoneInvalid)
            .MaximumLength(OrganizationLimits.TimeZoneMaxLength).WithMessage(PlatformMessages.TimeZoneInvalid)
            .Must(IsIanaTimeZone).WithMessage(PlatformMessages.TimeZoneInvalid);
    }

    /// <summary>True for an IANA id the server knows, such as Asia/Kolkata; Windows ids are refused.</summary>
    private static bool IsIanaTimeZone(string? id) =>
        !string.IsNullOrWhiteSpace(id)
        && (id.Trim() == "UTC" || TimeZoneInfo.TryConvertIanaIdToWindowsId(id.Trim(), out _));
}
