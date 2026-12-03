using FluentValidation;
using Workora.Application.Features.Users.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Users.Validators;

/// <summary>
/// Validator for <see cref="AdminResetPasswordCommand"/>.
/// </summary>
public class AdminResetPasswordCommandValidator : AbstractValidator<AdminResetPasswordCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AdminResetPasswordCommandValidator"/> class.
    /// </summary>
    public AdminResetPasswordCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage(UserMessages.UserIDMustBeGreaterThan);

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage(UserMessages.NewPasswordIsRequired)
            .MinimumLength(8).WithMessage(UserMessages.NewPasswordMustBeAtLeast);
    }
}
