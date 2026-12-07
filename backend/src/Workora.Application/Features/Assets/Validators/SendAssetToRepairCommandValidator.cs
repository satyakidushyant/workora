using FluentValidation;
using Workora.Application.Features.Assets.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="SendAssetToRepairCommand"/>.</summary>
public class SendAssetToRepairCommandValidator : AbstractValidator<SendAssetToRepairCommand>
{
    /// <summary>Builds the rules.</summary>
    public SendAssetToRepairCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.SentDate).NotEmpty().WithMessage(AssetMessages.EnterDate);
        RuleFor(x => x.Issue).NotEmpty().WithMessage(AssetMessages.SayWhatIsWrong)
            .Must(s => !string.IsNullOrWhiteSpace(s)).WithMessage(AssetMessages.SayWhatIsWrong)
            .MaximumLength(AssetRepairLimits.IssueMaxLength);
        RuleFor(x => x.Vendor).MaximumLength(AssetRepairLimits.VendorMaxLength);
    }
}
