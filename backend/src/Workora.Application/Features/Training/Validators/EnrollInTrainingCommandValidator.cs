using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Shared.Constants.Messages;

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
        RuleFor(x => x.TrainingProgramId).GreaterThan(0).WithMessage(TrainingMessages.ValidProgramIDIsRequired);
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(TrainingMessages.ValidEmployeeIDIsRequired);
    }
}
