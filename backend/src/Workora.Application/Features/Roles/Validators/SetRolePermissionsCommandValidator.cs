using FluentValidation;
using Workora.Application.Features.Roles.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Roles.Validators;

/// <summary>
/// Validator for <see cref="SetRolePermissionsCommand"/>.
/// </summary>
public class SetRolePermissionsCommandValidator : AbstractValidator<SetRolePermissionsCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public SetRolePermissionsCommandValidator()
    {
        RuleFor(x => x.RoleId)
            .GreaterThan(0).WithMessage(RoleMessages.ValidRoleIDIsRequired);

        RuleFor(x => x.PermissionIds)
            .NotNull().WithMessage(RoleMessages.PermissionIDsListMustNotBe);
    }
}
