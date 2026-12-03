using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="UpdateGoalCommand"/>.</summary>
public class UpdateGoalCommandValidator : GoalFieldsValidator<UpdateGoalCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateGoalCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}
