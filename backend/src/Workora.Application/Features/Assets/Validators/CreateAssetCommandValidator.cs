using FluentValidation;
using MediatR;
using Workora.Application.Features.Assets.Commands;

namespace Workora.Application.Features.Assets.Validators;

/// <summary>Validates <see cref="CreateAssetCommand"/>.</summary>
public class CreateAssetCommandValidator : AssetFieldsValidator<CreateAssetCommand> { }
