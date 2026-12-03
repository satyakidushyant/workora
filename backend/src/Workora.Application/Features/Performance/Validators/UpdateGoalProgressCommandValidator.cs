using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Validates <see cref="UpdateGoalProgressCommand"/>.</summary>
public class UpdateGoalProgressCommandValidator : AbstractValidator<UpdateGoalProgressCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateGoalProgressCommandValidator()
    {
        RuleFor(x => x.Progress).InclusiveBetween(0, 100).WithMessage("Progress goes from 0 to 100.");
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
