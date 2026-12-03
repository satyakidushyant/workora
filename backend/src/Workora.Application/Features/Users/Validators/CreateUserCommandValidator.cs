using FluentValidation;
using Workora.Application.Features.Users.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Users.Validators;

/// <summary>
/// Validator for <see cref="CreateUserCommand"/>.
/// </summary>
public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateUserCommandValidator"/> class.
    /// </summary>
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(UserMessages.EmailAddressIsRequired)
            .EmailAddress().WithMessage(UserMessages.ValidEmailAddressIsRequired);

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage(UserMessages.FirstNameIsRequired)
            .MaximumLength(100).WithMessage(UserMessages.FirstNameMustNotExceed100);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage(UserMessages.LastNameIsRequired)
            .MaximumLength(100).WithMessage(UserMessages.LastNameMustNotExceed100);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(UserMessages.PasswordIsRequired)
            .MinimumLength(8).WithMessage(UserMessages.PasswordMustBeAtLeast8);
    }
}
