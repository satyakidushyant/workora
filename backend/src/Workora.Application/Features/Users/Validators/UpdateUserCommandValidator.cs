using FluentValidation;
using Workora.Application.Features.Users.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Users.Validators;

/// <summary>
/// Validator for <see cref="UpdateUserCommand"/>.
/// </summary>
public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateUserCommandValidator"/> class.
    /// </summary>
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage(UserMessages.UserIDMustBeGreaterThan);

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage(UserMessages.FirstNameIsRequired)
            .MaximumLength(100).WithMessage(UserMessages.FirstNameMustNotExceed100);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage(UserMessages.LastNameIsRequired)
            .MaximumLength(100).WithMessage(UserMessages.LastNameMustNotExceed100);
    }
}
