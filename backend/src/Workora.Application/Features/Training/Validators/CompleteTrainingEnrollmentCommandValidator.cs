using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Training.Validators;

/// <summary>
/// Validator for <see cref="CompleteTrainingEnrollmentCommand"/>.
/// </summary>
public class CompleteTrainingEnrollmentCommandValidator : AbstractValidator<CompleteTrainingEnrollmentCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CompleteTrainingEnrollmentCommand"/>.
    /// </summary>
    public CompleteTrainingEnrollmentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(TrainingMessages.ValidIdIsRequired);
    }
}
