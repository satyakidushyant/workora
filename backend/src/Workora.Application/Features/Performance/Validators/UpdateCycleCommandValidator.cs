using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="UpdateCycleCommand"/>.</summary>
public class UpdateCycleCommandValidator : CycleFieldsValidator<UpdateCycleCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateCycleCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}
