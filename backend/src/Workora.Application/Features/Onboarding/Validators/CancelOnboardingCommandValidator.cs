using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>Validates <see cref="CancelOnboardingCommand"/>.</summary>
public class CancelOnboardingCommandValidator : AbstractValidator<CancelOnboardingCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CancelOnboardingCommandValidator"/> class.</summary>
    public CancelOnboardingCommandValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage(OnboardingMessages.ReasonIsRequired)
            .MaximumLength(500).WithMessage(OnboardingMessages.TextTooLong);
    }
}
