using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>Validates <see cref="CreateChecklistItemCommand"/>.</summary>
public class CreateChecklistItemCommandValidator : AbstractValidator<CreateChecklistItemCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CreateChecklistItemCommandValidator"/> class.</summary>
    public CreateChecklistItemCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage(OnboardingMessages.TitleIsRequired)
            .MaximumLength(150).WithMessage(OnboardingMessages.TextTooLong);
        RuleFor(x => x.Description).MaximumLength(1000).WithMessage(OnboardingMessages.TextTooLong);
        RuleFor(x => x.Owner).IsInEnum().WithMessage(OnboardingMessages.ChooseOwner);
        RuleFor(x => x.DocumentType).IsInEnum().WithMessage(OnboardingMessages.ChooseDocument);
        RuleFor(x => x.DueDays).InclusiveBetween(OnboardingLimits.DueDaysMin, OnboardingLimits.DueDaysMax)
            .WithMessage(string.Format(OnboardingMessages.DueDaysOutOfRangeFormat, OnboardingLimits.DueDaysMin, OnboardingLimits.DueDaysMax));
    }
}
