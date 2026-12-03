using FluentValidation;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.SuperAdmin.Validators;

/// <summary>
/// Validator for <see cref="ReactivateOrganizationCommand"/>.
/// </summary>
public class ReactivateOrganizationCommandValidator : AbstractValidator<ReactivateOrganizationCommand>
{
    /// <summary>
    /// Initializes validation rules for ReactivateOrganizationCommand.
    /// </summary>
    public ReactivateOrganizationCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(PlatformMessages.ValidOrganizationIDIsRequired);
    }
}
