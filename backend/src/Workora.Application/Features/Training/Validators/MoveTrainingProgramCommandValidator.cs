using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Training.Validators;

/// <summary>Validates <see cref="MoveTrainingProgramCommand"/>.</summary>
public class MoveTrainingProgramCommandValidator : AbstractValidator<MoveTrainingProgramCommand>
{
    /// <summary>Initializes a new instance of the <see cref="MoveTrainingProgramCommandValidator"/> class.</summary>
    public MoveTrainingProgramCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
        RuleFor(x => x.Reason).Must(r => !string.IsNullOrWhiteSpace(r))
            .When(x => x.Move == TrainingProgramMove.Cancel)
            .WithMessage(TrainingMessages.ReasonIsRequired);
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage(TrainingMessages.TextTooLong);
    }
}
