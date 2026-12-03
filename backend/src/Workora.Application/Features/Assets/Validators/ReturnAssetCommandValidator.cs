using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.Commands;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="ReturnAssetCommand"/>.</summary>
public class ReturnAssetCommandValidator : AbstractValidator<ReturnAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReturnAssetCommandValidator()
    {
        RuleFor(x => x.ReturnedDate).NotEmpty().WithMessage("Enter the date.");
        RuleFor(x => x.Condition).NotEmpty().When(x => x.NeedsRepair).WithMessage("Say what needs repairing.");
        RuleFor(x => x.Condition).MaximumLength(500);
    }
}
