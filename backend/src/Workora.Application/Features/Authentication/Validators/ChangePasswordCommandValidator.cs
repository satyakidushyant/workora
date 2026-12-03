using FluentValidation;
using Workora.Application.Features.Authentication.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Authentication.Validators;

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
        RuleFor(v => v.OldPassword).NotEmpty().WithMessage(AuthMessages.EnterYourCurrentPassword);
        RuleFor(v => v.NewPassword).NotEqual(v => v.OldPassword).WithMessage(AuthMessages.ChoosePasswordDifferentFromCurrentOne);
        RuleFor(v => v.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[A-Z]").WithMessage(AuthMessages.PasswordMustContainAtLeastOne)
            .Matches("[a-z]").WithMessage(AuthMessages.PasswordMustContainAtLeastOneLowercaseLetter)
            .Matches("[0-9]").WithMessage(AuthMessages.PasswordMustContainAtLeastOneDigit)
            .Matches("[^a-zA-Z0-9]").WithMessage(AuthMessages.PasswordMustContainAtLeastOneSpecialCharacter);
    }
}
