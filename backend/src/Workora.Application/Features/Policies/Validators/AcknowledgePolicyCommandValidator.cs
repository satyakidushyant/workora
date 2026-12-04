using FluentValidation;
using Workora.Application.Features.Policies.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Policies.Validators;

/// <summary>Validates <see cref="AcknowledgePolicyCommand"/>.</summary>
public class AcknowledgePolicyCommandValidator : AbstractValidator<AcknowledgePolicyCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AcknowledgePolicyCommandValidator()
    {
        RuleFor(x => x.VersionNumber).GreaterThan(0).WithMessage(PolicyMessages.VersionNotFound);
    }
}
