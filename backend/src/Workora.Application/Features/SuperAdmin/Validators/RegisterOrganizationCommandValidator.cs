using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;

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
            .NotEmpty().WithMessage("Organization name is required.")
            .MaximumLength(150).WithMessage("Organization name must not exceed 150 characters.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Organization code is required.")
            .MaximumLength(20).WithMessage("Organization code must not exceed 20 characters.")
            .Matches("^[A-Za-z0-9_-]+$").WithMessage("Organization code may contain only letters, digits, '-' and '_'.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Organization email is required.")
            .EmailAddress().WithMessage("Organization email is not valid.");

        RuleFor(x => x.OwnerEmail)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.OwnerEmail))
            .WithMessage("Owner email is not valid.");

        RuleFor(x => x.OwnerFirstName).MaximumLength(100);
        RuleFor(x => x.OwnerLastName).MaximumLength(100);

        RuleFor(x => x.FiscalYearStartMonth)
            .InclusiveBetween(1, 12).WithMessage("Fiscal year start month must be between 1 and 12.");

        RuleFor(x => x.PlanId)
            .GreaterThan(0).When(x => x.PlanId.HasValue);
    }
}
