using FluentValidation;
using Workora.Application.Features.Assets.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="ReturnAssetCommand"/>.</summary>
public class ReturnAssetCommandValidator : AbstractValidator<ReturnAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReturnAssetCommandValidator()
    {
        RuleFor(x => x.ReturnedDate).NotEmpty().WithMessage(AssetMessages.EnterDate);
        RuleFor(x => x.Condition).NotEmpty().When(x => x.NeedsRepair).WithMessage(AssetMessages.SayWhatNeedsRepairing);
        RuleFor(x => x.Condition).MaximumLength(500);
    }
}
