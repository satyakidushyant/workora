using FluentValidation;
using Workora.Application.Features.Performance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Performance.Validators;

/// <summary>Shared rules for cycles.</summary>
public abstract class CycleFieldsValidator<T> : AbstractValidator<T> where T : CycleFields
{
    /// <summary>Initializes the rules.</summary>
    protected CycleFieldsValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage(PerformanceMessages.EnterName).MaximumLength(100);
        RuleFor(x => x.PeriodStart).NotEmpty().WithMessage(PerformanceMessages.EnterFirstDayOfPeriod);
        RuleFor(x => x.PeriodEnd).NotEmpty().WithMessage(PerformanceMessages.EnterLastDayOfPeriod)
            .GreaterThanOrEqualTo(x => x.PeriodStart).WithMessage(PerformanceMessages.PeriodCannotEndBeforeItStarts);
        RuleFor(x => x.DueDate).NotEmpty().WithMessage(PerformanceMessages.EnterWhenReviewsAreDue)
            .GreaterThanOrEqualTo(x => x.PeriodStart).WithMessage(PerformanceMessages.ReviewsCannotBeDueBeforePeriod);
    }
}
