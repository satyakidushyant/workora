using FluentValidation;
using Workora.Application.Features.Users.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Users.Validators;

/// <summary>
/// Validator for <see cref="AssignUserRolesCommand"/>.
/// </summary>
public class AssignUserRolesCommandValidator : AbstractValidator<AssignUserRolesCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AssignUserRolesCommandValidator"/> class.
    /// </summary>
    public AssignUserRolesCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage(UserMessages.UserIDMustBeGreaterThan);

        RuleFor(x => x.RoleIds)
            .NotNull().WithMessage(UserMessages.RoleIDsListCannotBeNull);
    }
}
