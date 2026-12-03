using FluentValidation;
using MediatR;
using Workora.Application.Features.Authentication.Commands;

namespace Workora.Application.Features.Authentication.Validators;

/// <summary>
/// Validates <see cref="SwitchCompanyCommand"/>.
/// </summary>
public class SwitchCompanyCommandValidator : AbstractValidator<SwitchCompanyCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SwitchCompanyCommandValidator"/> class.
    /// </summary>
    public SwitchCompanyCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
        RuleFor(x => x.CompanyUuid).NotEmpty();
    }
}
