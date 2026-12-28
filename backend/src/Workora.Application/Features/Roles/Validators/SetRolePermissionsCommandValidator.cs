using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Roles.Commands;
using Workora.Domain.Entities;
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
    /// <param name="ids">Checks the permissions exist.</param>
    public SetRolePermissionsCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.RoleId)
            .NotEmpty().WithMessage(RoleMessages.ValidRoleIDIsRequired);

        RuleFor(x => x.PermissionIds)
            .NotNull().WithMessage(RoleMessages.PermissionIDsListMustNotBe);

        RuleFor(x => x.PermissionIds)
            .MustAsync((permissionIds, ct) => ids.AllExistAsync<Permission>(permissionIds, ct)).WithMessage(ReferenceMessages.PermissionsNotFound);
    }
}
