using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.Commands;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Rules shared by create and update.</summary>
public abstract class AssetFieldsValidator<T> : AbstractValidator<T> where T : AssetFields
{
    /// <summary>Initializes the rules.</summary>
    protected AssetFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(150);
        RuleFor(x => x.AssetTag).NotEmpty().WithMessage("Enter the asset tag.").MaximumLength(50)
            .Matches("^[A-Za-z0-9][A-Za-z0-9._/-]*$").WithMessage("Use letters, digits, dots, dashes or slashes.");
        RuleFor(x => x.Category).NotEmpty().WithMessage("Enter a category.").MaximumLength(100);
        RuleFor(x => x.SerialNumber).MaximumLength(100);
        RuleFor(x => x.PurchaseCost).InclusiveBetween(0m, 100_000_000m).When(x => x.PurchaseCost.HasValue)
            .WithMessage("Enter a cost between 0 and 10,00,00,000.");
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
