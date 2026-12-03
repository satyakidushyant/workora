using FluentValidation;
using Workora.Application.Features.Policies.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Policies.Validators;

/// <summary>
/// Validator for <see cref="CreatePolicyVersionCommand"/>.
/// </summary>
public class CreatePolicyVersionCommandValidator : AbstractValidator<CreatePolicyVersionCommand>
{
    /// <summary>
    /// Initializes validation rules for CreatePolicyVersionCommand.
    /// </summary>
    public CreatePolicyVersionCommandValidator()
    {
        RuleFor(x => x.PolicyId).GreaterThan(0).WithMessage(PolicyMessages.ValidPolicyIDIsRequired);
        RuleFor(x => x.VersionNumber).NotEmpty().WithMessage(PolicyMessages.VersionNumberIsRequired);
        RuleFor(x => x.Content).NotEmpty().WithMessage(PolicyMessages.PolicyContentIsRequired);
    }
}
