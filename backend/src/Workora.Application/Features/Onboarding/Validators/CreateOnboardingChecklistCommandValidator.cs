using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>
/// Validator for <see cref="CreateOnboardingChecklistCommand"/>.
/// </summary>
public class CreateOnboardingChecklistCommandValidator : AbstractValidator<CreateOnboardingChecklistCommand>
{
    /// <summary>
    /// Initializes validation rules for creating an onboarding checklist.
    /// </summary>
    public CreateOnboardingChecklistCommandValidator()
    {
        RuleFor(x => x.TaskName).NotEmpty().MaximumLength(150).WithMessage(OnboardingMessages.TaskNameIsRequiredAndCannot);
        RuleFor(x => x.AssignedRole).NotEmpty().MaximumLength(50).WithMessage(OnboardingMessages.AssignedRoleIsRequired);
    }
}
