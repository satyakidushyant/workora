using FluentValidation;
using Workora.Application.Features.Performance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="UpdateGoalProgressCommand"/>.</summary>
public class UpdateGoalProgressCommandValidator : AbstractValidator<UpdateGoalProgressCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateGoalProgressCommandValidator()
    {
        RuleFor(x => x.Progress).InclusiveBetween(0, 100).WithMessage(PerformanceMessages.ProgressGoesFrom0To100);
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
