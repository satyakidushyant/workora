using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.Commands;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="ChangeAssetStatusCommand"/>.</summary>
public class ChangeAssetStatusCommandValidator : AbstractValidator<ChangeAssetStatusCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ChangeAssetStatusCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Change).IsInEnum();
    }
}
