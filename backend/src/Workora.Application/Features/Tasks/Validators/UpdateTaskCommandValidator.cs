using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.Commands;

namespace Workora.Application.Features.Tasks.Validators;

/// <summary>Validates <see cref="UpdateTaskCommand"/>.</summary>
public class UpdateTaskCommandValidator : TaskFieldsValidator<UpdateTaskCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateTaskCommandValidator() => RuleFor(x => x.Id).GreaterThan(0);
}
