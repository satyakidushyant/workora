using FluentValidation;
using Workora.Application.Features.Policies.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Policies.Validators;

/// <summary>Validates <see cref="SavePolicyDraftCommand"/>.</summary>
public class SavePolicyDraftCommandValidator : AbstractValidator<SavePolicyDraftCommand>
{
    /// <summary>Initializes the rules.</summary>
    public SavePolicyDraftCommandValidator()
    {
        RuleFor(x => x.Content).MaximumLength(PolicyLimits.ContentMax).WithMessage(PolicyMessages.TextTooLong);
        RuleFor(x => x.ChangeNote).MaximumLength(PolicyLimits.ChangeNoteMax).WithMessage(PolicyMessages.TextTooLong);
    }
}
