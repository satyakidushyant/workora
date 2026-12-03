using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="UpdateOrganizationCommand"/>.
/// </summary>
public class UpdateOrganizationCommandValidator : AbstractValidator<UpdateOrganizationCommand>
{
    /// <summary>
    /// Initializes validation rules for UpdateOrganizationCommand.
    /// </summary>
    public UpdateOrganizationCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PlatformMessages.ValidOrganizationIDIsRequired);
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(PlatformMessages.OrganizationNameIsRequired)
            .MaximumLength(150).WithMessage(PlatformMessages.OrganizationNameMustNotExceed150);

        RuleFor(x => x.FiscalYearStartMonth)
            .InclusiveBetween(1, 12).WithMessage(PlatformMessages.FiscalYearStartMonthMustBe);
    }
}
