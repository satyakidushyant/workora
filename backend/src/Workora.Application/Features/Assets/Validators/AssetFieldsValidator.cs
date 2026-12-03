using FluentValidation;
using Workora.Application.Features.Assets.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Rules shared by create and update.</summary>
public abstract class AssetFieldsValidator<T> : AbstractValidator<T> where T : AssetFields
{
    /// <summary>Initializes the rules.</summary>
    protected AssetFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(AssetMessages.EnterName).MaximumLength(150);
        RuleFor(x => x.AssetTag).NotEmpty().WithMessage(AssetMessages.EnterAssetTag).MaximumLength(50)
            .Matches("^[A-Za-z0-9][A-Za-z0-9._/-]*$").WithMessage(AssetMessages.UseLettersDigitsDotsDashesOr);
        RuleFor(x => x.Category).NotEmpty().WithMessage(AssetMessages.EnterCategory).MaximumLength(100);
        RuleFor(x => x.SerialNumber).MaximumLength(100);
        RuleFor(x => x.PurchaseCost).InclusiveBetween(0m, 100_000_000m).When(x => x.PurchaseCost.HasValue)
            .WithMessage(AssetMessages.EnterCostBetween0And10);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
