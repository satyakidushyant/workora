using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Shared rules for goals.</summary>
public abstract class GoalFieldsValidator<T> : AbstractValidator<T> where T : GoalFields
{
    /// <summary>Initializes the rules.</summary>
    protected GoalFieldsValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Enter a title.").MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.TargetDate).NotEmpty().WithMessage("Enter the target date.");
    }
}
