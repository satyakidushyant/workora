using FluentValidation;
using Workora.Application.Features.Policies.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Policies.Validators;

/// <summary>Validates <see cref="SetPolicyDraftFileCommand"/>.</summary>
public class SetPolicyDraftFileCommandValidator : AbstractValidator<SetPolicyDraftFileCommand>
{
    /// <summary>Initializes the rules.</summary>
    public SetPolicyDraftFileCommandValidator()
    {
        RuleFor(x => x.File).NotNull().When(x => !x.Remove).WithMessage(PolicyMessages.FileIsRequired);
        When(x => x.File != null, () =>
        {
            RuleFor(x => x.File!.Length).GreaterThan(0).WithMessage(PolicyMessages.FileIsEmpty)
                .LessThanOrEqualTo(PolicyLimits.MaxFileBytes).WithMessage(PolicyMessages.FileTooLarge)
                .OverridePropertyName("File");
            RuleFor(x => x.File!.FileName)
                .Must(n => PolicyLimits.FileTypes.ContainsKey(Path.GetExtension(n).ToLowerInvariant()))
                .WithMessage(PolicyMessages.FileTypeNotAllowed)
                .OverridePropertyName("File");
        });
    }
}
