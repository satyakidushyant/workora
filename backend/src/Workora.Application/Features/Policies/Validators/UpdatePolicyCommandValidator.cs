using FluentValidation;
using Workora.Application.Features.Policies.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Policies.Validators;

/// <summary>Validates <see cref="UpdatePolicyCommand"/>.</summary>
public class UpdatePolicyCommandValidator : AbstractValidator<UpdatePolicyCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdatePolicyCommandValidator()
    {
        RuleFor(x => x.Title).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage(PolicyMessages.TitleIsRequired)
            .MaximumLength(PolicyLimits.TitleMax).WithMessage(PolicyMessages.TextTooLong);
        RuleFor(x => x.Category).IsInEnum().WithMessage(PolicyMessages.ChooseCategory);
        RuleFor(x => x.Summary).MaximumLength(PolicyLimits.SummaryMax).WithMessage(PolicyMessages.TextTooLong);
    }
}
