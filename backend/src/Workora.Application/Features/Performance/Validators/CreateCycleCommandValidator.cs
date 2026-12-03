using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="CreateCycleCommand"/>.</summary>
public class CreateCycleCommandValidator : CycleFieldsValidator<CreateCycleCommand> { }
