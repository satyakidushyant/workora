using FluentValidation;
using Workora.Application.Features.Authentication.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Authentication.Validators;

/// <summary>Validates <see cref="RevokeMySessionCommand"/>.</summary>
public class RevokeMySessionCommandValidator : AbstractValidator<RevokeMySessionCommand>
{
    /// <summary>Initializes a new instance of the <see cref="RevokeMySessionCommandValidator"/> class.</summary>
    public RevokeMySessionCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty().WithMessage(AuthMessages.ChooseSession);
    }
}
