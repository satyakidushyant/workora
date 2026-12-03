using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.Commands;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="UpdateAssetCommand"/>.</summary>
public class UpdateAssetCommandValidator : AssetFieldsValidator<UpdateAssetCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateAssetCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}
