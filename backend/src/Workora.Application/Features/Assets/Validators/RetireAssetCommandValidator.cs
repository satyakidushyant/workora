using FluentValidation;
using Workora.Application.Features.Assets.Commands;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="RetireAssetCommand"/>.</summary>
public class RetireAssetCommandValidator : AbstractValidator<RetireAssetCommand>
{
    /// <summary>Builds the rules.</summary>
    public RetireAssetCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
