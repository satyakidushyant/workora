using FluentValidation;
using Workora.Application.Features.Users.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Users.Validators;

/// <summary>
/// Validates <see cref="SetUserCompanyAccessCommand"/>.
/// </summary>
public class SetUserCompanyAccessCommandValidator : AbstractValidator<SetUserCompanyAccessCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetUserCompanyAccessCommandValidator"/> class.
    /// </summary>
    public SetUserCompanyAccessCommandValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.CompanyUuids).NotEmpty().WithMessage(UserMessages.AtLeastOneCompanyIsRequired);
        RuleFor(x => x.DefaultCompanyUuid).NotEmpty()
            .Must((cmd, uuid) => cmd.CompanyUuids != null && cmd.CompanyUuids.Contains(uuid))
            .WithMessage(UserMessages.DefaultCompanyMustBeOneOf);
    }
}
