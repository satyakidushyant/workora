using FluentValidation;
using MediatR;
using Workora.Application.Features.SuperAdmin.Commands;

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
            .NotEmpty().WithMessage("Plan name is required.")
            .MaximumLength(100).WithMessage("Plan name must not exceed 100 characters.");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Price cannot be negative.");

        RuleFor(x => x.MaxEmployees)
            .GreaterThan(0).WithMessage("Max employees must be greater than zero.");
    }
}
