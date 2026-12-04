using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>Validates <see cref="AddOnboardingItemCommand"/>.</summary>
public class AddOnboardingItemCommandValidator : AbstractValidator<AddOnboardingItemCommand>
{
    /// <summary>Initializes a new instance of the <see cref="AddOnboardingItemCommandValidator"/> class.</summary>
    public AddOnboardingItemCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage(OnboardingMessages.TitleIsRequired)
            .MaximumLength(150).WithMessage(OnboardingMessages.TextTooLong);
        RuleFor(x => x.Description).MaximumLength(1000).WithMessage(OnboardingMessages.TextTooLong);
        RuleFor(x => x.Owner).IsInEnum().WithMessage(OnboardingMessages.ChooseOwner);
        RuleFor(x => x.DocumentType).IsInEnum().WithMessage(OnboardingMessages.ChooseDocument);
        RuleFor(x => x.DueDate).NotEmpty().WithMessage(OnboardingMessages.DueDateIsRequired);
    }
}
