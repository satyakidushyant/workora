using FluentValidation;
using Workora.Application.Features.Assets.Queries;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="GetAssetRepairsQuery"/>.</summary>
public class GetAssetRepairsQueryValidator : AbstractValidator<GetAssetRepairsQuery>
{
    /// <summary>Builds the rules.</summary>
    public GetAssetRepairsQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue).WithMessage(AssetMessages.EnterYearBetween2000And2100);
    }
}
