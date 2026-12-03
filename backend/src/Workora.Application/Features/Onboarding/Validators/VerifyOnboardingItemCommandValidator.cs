using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>
/// Validator for <see cref="VerifyOnboardingItemCommand"/>.
/// </summary>
public class VerifyOnboardingItemCommandValidator : AbstractValidator<VerifyOnboardingItemCommand>
{
    /// <summary>
    /// Initializes validation rules for verifying an onboarding item.
    /// </summary>
    public VerifyOnboardingItemCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(OnboardingMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.ChecklistId).GreaterThan(0).WithMessage(OnboardingMessages.ValidChecklistIDIsRequired);
    }
}
