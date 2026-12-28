using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Roles.Commands;
using Workora.Domain.Entities;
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
    /// <param name="ids">Checks the permissions exist.</param>
    public CreateRoleCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(RoleMessages.RoleNameIsRequired)
            .MaximumLength(100).WithMessage(RoleMessages.RoleNameMustNotExceed100);

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage(RoleMessages.DescriptionMustNotExceed500Characters);

        RuleFor(x => x.PermissionIds)
            .MustAsync((permissionIds, ct) => ids.AllExistAsync<Permission>(permissionIds, ct)).WithMessage(ReferenceMessages.PermissionsNotFound);
    }
}
