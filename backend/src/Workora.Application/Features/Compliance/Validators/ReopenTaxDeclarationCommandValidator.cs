using FluentValidation;
using Workora.Application.Features.Compliance.Commands;

namespace Workora.Application.Features.Compliance.Validators;

/// <summary>Checks <see cref="ReopenTaxDeclarationCommand"/>.</summary>
public class ReopenTaxDeclarationCommandValidator : AbstractValidator<ReopenTaxDeclarationCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ReopenTaxDeclarationCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}
