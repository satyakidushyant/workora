using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="UpdateSubscriptionPlanCommand"/>.
/// </summary>
public class UpdateSubscriptionPlanCommandValidator : AbstractValidator<UpdateSubscriptionPlanCommand>
{
    /// <summary>
    /// Initializes the validation rules.
    /// </summary>
    public UpdateSubscriptionPlanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PlatformMessages.ValidSubscriptionPlanIDIsRequired);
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
        RuleFor(x => x.MaxCompanies!.Value)
            .InclusiveBetween(1, PlanLimits.MaxCompaniesLimit).WithMessage(PlatformMessages.PlanMaxCompaniesRange)
            .When(x => x.MaxCompanies.HasValue);
        RuleFor(x => x.TrialDays!.Value)
            .InclusiveBetween(0, PlanLimits.TrialDaysMax).WithMessage(PlatformMessages.PlanTrialDaysRange)
            .When(x => x.TrialDays.HasValue);
    }
}
