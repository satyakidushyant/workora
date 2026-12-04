using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>Validates <see cref="MoveOnboardingItemCommand"/>.</summary>
public class MoveOnboardingItemCommandValidator : AbstractValidator<MoveOnboardingItemCommand>
{
    /// <summary>Initializes a new instance of the <see cref="MoveOnboardingItemCommandValidator"/> class.</summary>
    public MoveOnboardingItemCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
        RuleFor(x => x.Note).Must(n => !string.IsNullOrWhiteSpace(n))
            .When(x => x.Move is OnboardingItemMove.SendBack or OnboardingItemMove.Waive)
            .WithMessage(OnboardingMessages.ReasonIsRequired);
        RuleFor(x => x.Note).MaximumLength(500).WithMessage(OnboardingMessages.TextTooLong);
    }
}
