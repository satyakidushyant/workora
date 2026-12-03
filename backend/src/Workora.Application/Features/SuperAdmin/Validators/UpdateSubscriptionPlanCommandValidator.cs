using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="UpdateSubscriptionPlanCommand"/>.
/// </summary>
public class UpdateSubscriptionPlanCommandValidator : AbstractValidator<UpdateSubscriptionPlanCommand>
{
    /// <summary>
    /// Initializes validation rules for UpdateSubscriptionPlanCommand.
    /// </summary>
    public UpdateSubscriptionPlanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PlatformMessages.ValidSubscriptionPlanIDIsRequired);
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(PlatformMessages.PlanNameIsRequired)
            .MaximumLength(100).WithMessage(PlatformMessages.PlanNameMustNotExceed100);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0).WithMessage(PlatformMessages.PriceCannotBeNegative);
        RuleFor(x => x.MaxEmployees).GreaterThan(0).WithMessage(PlatformMessages.MaxEmployeesMustBeGreaterThan);
    }
}
