using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Training.Validators;

/// <summary>Validates <see cref="GiveTrainingFeedbackCommand"/>.</summary>
public class GiveTrainingFeedbackCommandValidator : AbstractValidator<GiveTrainingFeedbackCommand>
{
    /// <summary>Initializes a new instance of the <see cref="GiveTrainingFeedbackCommandValidator"/> class.</summary>
    public GiveTrainingFeedbackCommandValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(TrainingLimits.RatingMin, TrainingLimits.RatingMax)
            .WithMessage(TrainingMessages.RatingRange);
        RuleFor(x => x.Comment).MaximumLength(1000).WithMessage(TrainingMessages.TextTooLong);
    }
}
