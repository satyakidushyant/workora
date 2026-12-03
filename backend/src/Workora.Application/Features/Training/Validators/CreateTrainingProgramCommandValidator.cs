using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Training.Validators;

/// <summary>
/// Validator for <see cref="CreateTrainingProgramCommand"/>.
/// </summary>
public class CreateTrainingProgramCommandValidator : AbstractValidator<CreateTrainingProgramCommand>
{
    /// <summary>
    /// Initializes validation rules for training program creation.
    /// </summary>
    public CreateTrainingProgramCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(TrainingMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).WithMessage(TrainingMessages.TitleIsRequired);
        RuleFor(x => x.TrainerName).NotEmpty().MaximumLength(150).WithMessage(TrainingMessages.TrainerNameIsRequired);
        RuleFor(x => x.Capacity).GreaterThan(0).WithMessage(TrainingMessages.CapacityMustBeGreaterThanZero);
        RuleFor(x => x.EndDate).Must((cmd, end) => end >= cmd.StartDate).WithMessage(TrainingMessages.EndDateMustBeOnOr);
    }
}
