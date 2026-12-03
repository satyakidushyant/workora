using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="DeleteSubscriptionPlanCommand"/>.
/// </summary>
public class DeleteSubscriptionPlanCommandValidator : AbstractValidator<DeleteSubscriptionPlanCommand>
{
    /// <summary>
    /// Initializes validation rules for DeleteSubscriptionPlanCommand.
    /// </summary>
    public DeleteSubscriptionPlanCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PlatformMessages.ValidSubscriptionPlanIDIsRequired);
    }
}
