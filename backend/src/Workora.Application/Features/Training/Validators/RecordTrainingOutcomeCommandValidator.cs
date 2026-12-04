using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Training.Validators;

/// <summary>Validates <see cref="RecordTrainingOutcomeCommand"/>.</summary>
public class RecordTrainingOutcomeCommandValidator : AbstractValidator<RecordTrainingOutcomeCommand>
{
    /// <summary>Initializes a new instance of the <see cref="RecordTrainingOutcomeCommandValidator"/> class.</summary>
    public RecordTrainingOutcomeCommandValidator()
    {
        RuleFor(x => x.Score).InclusiveBetween(TrainingLimits.ScoreMin, TrainingLimits.ScoreMax)
            .WithMessage(TrainingMessages.ScoreRange)
            .When(x => x.Score.HasValue);
    }
}
