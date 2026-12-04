using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Training.Validators;

/// <summary>Validates <see cref="CreateTrainingProgramCommand"/>.</summary>
public class CreateTrainingProgramCommandValidator : AbstractValidator<CreateTrainingProgramCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CreateTrainingProgramCommandValidator"/> class.</summary>
    public CreateTrainingProgramCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage(TrainingMessages.TitleIsRequired)
            .MaximumLength(200).WithMessage(TrainingMessages.TextTooLong);
        RuleFor(x => x.Description).MaximumLength(2000).WithMessage(TrainingMessages.TextTooLong);
        RuleFor(x => x.Category).IsInEnum().WithMessage(TrainingMessages.ChooseCategory);
        RuleFor(x => x.Mode).IsInEnum().WithMessage(TrainingMessages.ChooseMode);
        RuleFor(x => x.TrainerName).NotEmpty().WithMessage(TrainingMessages.TrainerIsRequired)
            .MaximumLength(150).WithMessage(TrainingMessages.TextTooLong);
        RuleFor(x => x.Location).MaximumLength(300).WithMessage(TrainingMessages.TextTooLong);
        RuleFor(x => x.StartDate).NotEqual(default(DateOnly)).WithMessage(TrainingMessages.StartDateIsRequired);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate).WithMessage(TrainingMessages.EndBeforeStart)
            .Must((x, end) => end.DayNumber - x.StartDate.DayNumber < TrainingLimits.MaxDurationDays).WithMessage(TrainingMessages.TooLong);
        RuleFor(x => x.Capacity).InclusiveBetween(TrainingLimits.CapacityMin, TrainingLimits.CapacityMax)
            .WithMessage(string.Format(TrainingMessages.CapacityRangeFormat, TrainingLimits.CapacityMin, TrainingLimits.CapacityMax))
            .When(x => x.Capacity.HasValue);
    }
}
