using FluentValidation;
using Workora.Application.Features.Authentication.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Authentication.Validators;

/// <summary>
/// Validator for the <see cref="ResetPasswordCommand"/>.
/// </summary>
public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ResetPasswordCommandValidator"/> class.
    /// </summary>
    public ResetPasswordCommandValidator()
    {
        RuleFor(v => v.Token).NotEmpty();
        RuleFor(v => v.Email).NotEmpty().EmailAddress();
        RuleFor(v => v.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[A-Z]").WithMessage(AuthMessages.PasswordMustContainAtLeastOne)
            .Matches("[a-z]").WithMessage(AuthMessages.PasswordMustContainAtLeastOneLowercaseLetter)
            .Matches("[0-9]").WithMessage(AuthMessages.PasswordMustContainAtLeastOneDigit)
            .Matches("[^a-zA-Z0-9]").WithMessage(AuthMessages.PasswordMustContainAtLeastOneSpecialCharacter);
    }
}
