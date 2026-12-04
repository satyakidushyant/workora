using FluentValidation;
using Workora.Application.Features.Training.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Training.Validators;

/// <summary>Validates <see cref="NominateForTrainingCommand"/>.</summary>
public class NominateForTrainingCommandValidator : AbstractValidator<NominateForTrainingCommand>
{
    /// <summary>Initializes a new instance of the <see cref="NominateForTrainingCommandValidator"/> class.</summary>
    public NominateForTrainingCommandValidator()
    {
        RuleFor(x => x.EmployeeIds).Must((x, ids) => ids.Count > 0 || x.DepartmentId.HasValue)
            .WithMessage(TrainingMessages.ChooseWhoToNominate);
        RuleFor(x => x.EmployeeIds).Must(ids => ids.Count <= TrainingLimits.MaxNominations)
            .WithMessage(TrainingMessages.TextTooLong);
    }
}
