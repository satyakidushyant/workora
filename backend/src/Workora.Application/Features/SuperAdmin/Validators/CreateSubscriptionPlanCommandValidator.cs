using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="CreateSubscriptionPlanCommand"/>.
/// </summary>
public class CreateSubscriptionPlanCommandValidator : AbstractValidator<CreateSubscriptionPlanCommand>
{
    /// <summary>
    /// Initializes validation rules for CreateSubscriptionPlanCommand.
    /// </summary>
    public CreateSubscriptionPlanCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(PlatformMessages.PlanNameIsRequired)
            .MaximumLength(100).WithMessage(PlatformMessages.PlanNameMustNotExceed100);

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage(PlatformMessages.PriceCannotBeNegative);

        RuleFor(x => x.MaxEmployees)
            .GreaterThan(0).WithMessage(PlatformMessages.MaxEmployeesMustBeGreaterThan);
    }
}
