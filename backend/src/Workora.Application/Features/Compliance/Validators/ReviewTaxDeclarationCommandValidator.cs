using FluentValidation;
using Workora.Application.Features.Compliance.Commands;
using Workora.Shared.Constants.Messages;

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
        RuleFor(x => x.Comments).MaximumLength(500).WithMessage(ComplianceMessages.KeepCommentUnder500Characters);
        RuleFor(x => x.Comments).NotEmpty().When(x => !x.Accept)
            .WithMessage(ComplianceMessages.AddCommentExplainingWhatEmployeeNeeds);
    }
}
