using FluentValidation;
using Workora.Application.Features.Roles.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Roles.Validators;

/// <summary>
/// Validator for <see cref="CloneRoleCommand"/>.
/// </summary>
public class CloneRoleCommandValidator : AbstractValidator<CloneRoleCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public CloneRoleCommandValidator()
    {
        RuleFor(x => x.SourceRoleId)
            .GreaterThan(0).WithMessage(RoleMessages.ValidSourceRoleIDIsRequired);

        RuleFor(x => x.NewName)
            .NotEmpty().WithMessage(RoleMessages.NewRoleNameIsRequired)
            .MaximumLength(100).WithMessage(RoleMessages.RoleNameMustNotExceed100);

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage(RoleMessages.DescriptionMustNotExceed500Characters);
    }
}
