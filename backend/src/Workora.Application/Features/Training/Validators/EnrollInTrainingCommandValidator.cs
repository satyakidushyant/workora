using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Training.Commands;

namespace Workora.Application.Features.Training.Validators;

/// <summary>
/// Validator for <see cref="EnrollInTrainingCommand"/>.
/// </summary>
public class EnrollInTrainingCommandValidator : AbstractValidator<EnrollInTrainingCommand>
{
    /// <summary>
    /// Initializes validation rules for enrolling in training.
    /// </summary>
    public EnrollInTrainingCommandValidator()
    {
        RuleFor(x => x.TrainingProgramId).GreaterThan(0).WithMessage("Valid program ID is required.");
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Valid employee ID is required.");
    }
}
