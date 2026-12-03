using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="CreateGoalCommand"/>.</summary>
public class CreateGoalCommandValidator : GoalFieldsValidator<CreateGoalCommand> { }
