using FluentValidation;
using MediatR;
using Workora.Application.Features.Tasks.Commands;

namespace Workora.Application.Features.Tasks.Validators;

/// <summary>Validates <see cref="CreateTaskCommand"/>.</summary>
public class CreateTaskCommandValidator : TaskFieldsValidator<CreateTaskCommand> { }
