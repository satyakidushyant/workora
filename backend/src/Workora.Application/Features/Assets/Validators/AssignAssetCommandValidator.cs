using FluentValidation;
using Workora.Application.Features.Assets.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="AssignAssetCommand"/>.</summary>
public class AssignAssetCommandValidator : AbstractValidator<AssignAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AssignAssetCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(AssetMessages.ChooseEmployee);
        RuleFor(x => x.AssignedDate).NotEmpty().WithMessage(AssetMessages.EnterDate);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
