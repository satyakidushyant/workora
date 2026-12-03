using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.Commands;

namespace Workora.Application.Features.Compliance.Validators;

/// <summary>
/// Validates <see cref="ReviewTaxDeclarationCommand"/>.
/// </summary>
public class ReviewTaxDeclarationCommandValidator : AbstractValidator<ReviewTaxDeclarationCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public ReviewTaxDeclarationCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Comments).MaximumLength(500).WithMessage("Keep the comment under 500 characters.");
        RuleFor(x => x.Comments).NotEmpty().When(x => !x.Accept)
            .WithMessage("Add a comment explaining what the employee needs to fix.");
    }
}
