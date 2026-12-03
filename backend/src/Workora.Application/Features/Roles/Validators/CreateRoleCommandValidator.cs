using FluentValidation;
using Workora.Application.Features.Roles.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Roles.Validators;

/// <summary>
/// Validator for <see cref="CreateRoleCommand"/>.
/// </summary>
public class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(RoleMessages.RoleNameIsRequired)
            .MaximumLength(100).WithMessage(RoleMessages.RoleNameMustNotExceed100);

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage(RoleMessages.DescriptionMustNotExceed500Characters);
    }
}
