using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="RegisterOrganizationCommand"/>.
/// </summary>
public class RegisterOrganizationCommandValidator : AbstractValidator<RegisterOrganizationCommand>
{
    /// <summary>
    /// Initializes validation rules for RegisterOrganizationCommand.
    /// </summary>
    public RegisterOrganizationCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(PlatformMessages.OrganizationNameIsRequired)
            .MaximumLength(150).WithMessage(PlatformMessages.OrganizationNameMustNotExceed150);

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage(PlatformMessages.OrganizationCodeIsRequired)
            .MaximumLength(20).WithMessage(PlatformMessages.OrganizationCodeMustNotExceed20)
            .Matches("^[A-Za-z0-9_-]+$").WithMessage(PlatformMessages.OrganizationCodeMayContainOnlyLetters);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(PlatformMessages.OrganizationEmailIsRequired)
            .EmailAddress().WithMessage(PlatformMessages.OrganizationEmailIsNotValid);

        RuleFor(x => x.OwnerEmail)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.OwnerEmail))
            .WithMessage(PlatformMessages.OwnerEmailIsNotValid);

        RuleFor(x => x.OwnerFirstName).MaximumLength(100);
        RuleFor(x => x.OwnerLastName).MaximumLength(100);

        RuleFor(x => x.FiscalYearStartMonth)
            .InclusiveBetween(1, 12).WithMessage(PlatformMessages.FiscalYearStartMonthMustBe);

        RuleFor(x => x.PlanId)
            .GreaterThan(0).When(x => x.PlanId.HasValue);
    }
}
