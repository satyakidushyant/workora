using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Commands;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Shared rules for cycles.</summary>
public abstract class CycleFieldsValidator<T> : AbstractValidator<T> where T : CycleFields
{
    /// <summary>Initializes the rules.</summary>
    protected CycleFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Enter a name.").MaximumLength(100);
        RuleFor(x => x.PeriodStart).NotEmpty().WithMessage("Enter the first day of the period.");
        RuleFor(x => x.PeriodEnd).NotEmpty().WithMessage("Enter the last day of the period.")
            .GreaterThanOrEqualTo(x => x.PeriodStart).WithMessage("The period cannot end before it starts.");
        RuleFor(x => x.DueDate).NotEmpty().WithMessage("Enter when reviews are due.")
            .GreaterThanOrEqualTo(x => x.PeriodStart).WithMessage("Reviews cannot be due before the period starts.");
    }
}
