using FluentValidation;
using MediatR;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Commands.SwitchCompany;

/// <summary>
/// Re-issues the caller's tokens with another allowed company as the active company.
/// The current refresh token is rotated, like a normal refresh.
/// </summary>
/// <param name="RefreshToken">The caller's current refresh token.</param>
/// <param name="CompanyUuid">The company to switch to.</param>
public record SwitchCompanyCommand(string RefreshToken, Guid CompanyUuid) : IRequest<ApiResponse<AuthResultDto>>;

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
