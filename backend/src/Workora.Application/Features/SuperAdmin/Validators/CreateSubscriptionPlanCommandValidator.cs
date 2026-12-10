using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="CreateSubscriptionPlanCommand"/>.
/// </summary>
public class CreateSubscriptionPlanCommandValidator : AbstractValidator<CreateSubscriptionPlanCommand>
{
    /// <summary>
    /// Initializes the validation rules.
    /// </summary>
    public CreateSubscriptionPlanCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(PlatformMessages.PlanNameIsRequired)
            .MaximumLength(PlanLimits.NameMaxLength).WithMessage(PlatformMessages.PlanNameMustNotExceed100);
        RuleFor(x => x.Description)
            .MaximumLength(PlanLimits.DescriptionMaxLength).WithMessage(PlatformMessages.PlanDescriptionTooLong);
        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage(PlatformMessages.PriceCannotBeNegative)
            .LessThanOrEqualTo(PlanLimits.PriceMax).WithMessage(PlatformMessages.PlanPriceTooHigh);
        RuleFor(x => x.MaxEmployees)
            .GreaterThan(0).WithMessage(PlatformMessages.MaxEmployeesMustBeGreaterThan)
            .LessThanOrEqualTo(PlanLimits.MaxEmployeesLimit).WithMessage(PlatformMessages.PlanMaxEmployeesTooHigh);
        RuleFor(x => x.BillingCycle)
            .IsInEnum().WithMessage(PlatformMessages.PlanBillingCycleInvalid);
        RuleForEach(x => x.Modules)
            .Must(m => !string.IsNullOrWhiteSpace(m) && ModuleCodes.IsKnown(m.Trim().ToUpperInvariant()))
            .WithMessage((_, m) => string.Format(PlatformMessages.PlanUnknownModuleFormat, m));
        RuleFor(x => x.Code)
            .MaximumLength(PlanLimits.CodeMaxLength).WithMessage(PlatformMessages.PlanCodeInvalid)
            .Matches(PlanLimits.CodePattern).WithMessage(PlatformMessages.PlanCodeInvalid)
            .When(x => !string.IsNullOrWhiteSpace(x.Code));
        RuleFor(x => x.MaxCompanies)
            .InclusiveBetween(1, PlanLimits.MaxCompaniesLimit).WithMessage(PlatformMessages.PlanMaxCompaniesRange);
        RuleFor(x => x.TrialDays)
            .InclusiveBetween(0, PlanLimits.TrialDaysMax).WithMessage(PlatformMessages.PlanTrialDaysRange);
    }
}
