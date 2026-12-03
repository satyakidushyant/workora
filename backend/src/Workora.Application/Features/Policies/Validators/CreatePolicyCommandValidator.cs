using FluentValidation;
using Workora.Application.Features.Policies.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Policies.Validators;

/// <summary>
/// Validator for <see cref="CreatePolicyCommand"/>.
/// </summary>
public class CreatePolicyCommandValidator : AbstractValidator<CreatePolicyCommand>
{
    /// <summary>
    /// Initializes validation rules for policy creation.
    /// </summary>
    public CreatePolicyCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(PolicyMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).WithMessage(PolicyMessages.TitleIsRequired);
        RuleFor(x => x.Content).NotEmpty().WithMessage(PolicyMessages.PolicyContentIsRequired);
        RuleFor(x => x.Version).NotEmpty().MaximumLength(50).WithMessage(PolicyMessages.VersionStringIsRequired);
    }
}
