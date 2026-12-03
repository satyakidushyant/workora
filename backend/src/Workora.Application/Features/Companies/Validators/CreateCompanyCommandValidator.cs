using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Companies.Commands;

namespace Workora.Application.Features.Companies.Validators;

/// <summary>
/// Validator for <see cref="CreateCompanyCommand"/>.
/// </summary>
public class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateCompanyCommandValidator"/> class.
    /// </summary>
    public CreateCompanyCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20).Matches("^[A-Za-z0-9_-]+$")
            .WithMessage("Company code may contain only letters, digits, '-' and '_'.");
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.FiscalYearStartMonth).InclusiveBetween(1, 12);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
    }
}
