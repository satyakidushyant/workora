using FluentValidation;

using Workora.Application.Features.Authentication.DTOs;
namespace Workora.Application.Features.Authentication.Commands.ChangePassword;

/// <summary>
/// Validator for the <see cref="ChangePasswordCommand"/>.
/// </summary>
public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ChangePasswordCommandValidator"/> class.
    /// </summary>
    public ChangePasswordCommandValidator()
    {
        RuleFor(v => v.OldPassword).NotEmpty().WithMessage("Enter your current password.");
        RuleFor(v => v.NewPassword).NotEqual(v => v.OldPassword).WithMessage("Choose a password different from the current one.");
        RuleFor(v => v.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");
    }
}
