using FluentValidation;
using Workora.Application.Features.Assets.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="CompleteAssetRepairCommand"/>.</summary>
public class CompleteAssetRepairCommandValidator : AbstractValidator<CompleteAssetRepairCommand>
{
    /// <summary>Builds the rules.</summary>
    public CompleteAssetRepairCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.ReturnedDate).NotEmpty().WithMessage(AssetMessages.EnterDate);
        RuleFor(x => x.Vendor).MaximumLength(AssetRepairLimits.VendorMaxLength);
        RuleFor(x => x.Cost).InclusiveBetween(0m, AssetRepairLimits.MaxCost).When(x => x.Cost.HasValue)
            .WithMessage(AssetMessages.EnterCostBetween0And10);
        RuleFor(x => x.Notes).MaximumLength(AssetRepairLimits.NotesMaxLength);
    }
}
