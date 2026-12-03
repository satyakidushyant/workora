using FluentValidation;
using Workora.Application.Features.Roles.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Roles.Validators;

/// <summary>
/// Validator for <see cref="UpdateRoleCommand"/>.
/// </summary>
public class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage(RoleMessages.ValidRoleIDIsRequired);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(RoleMessages.RoleNameIsRequired)
            .MaximumLength(100).WithMessage(RoleMessages.RoleNameMustNotExceed100);

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage(RoleMessages.DescriptionMustNotExceed500Characters);
    }
}
