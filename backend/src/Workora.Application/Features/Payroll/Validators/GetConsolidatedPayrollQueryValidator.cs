using FluentValidation;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>Checks the months of <see cref="GetConsolidatedPayrollQuery"/>.</summary>
public sealed class GetConsolidatedPayrollQueryValidator : AbstractValidator<GetConsolidatedPayrollQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetConsolidatedPayrollQueryValidator"/> class.</summary>
    public GetConsolidatedPayrollQueryValidator()
    {
        RuleFor(q => q.From).Must(m => m is null || ConsolidatedPayroll.ParseMonth(m) is not null).WithMessage(ConsolidatedPayrollMessages.MonthInvalid);
        RuleFor(q => q.To).Must(m => m is null || ConsolidatedPayroll.ParseMonth(m) is not null).WithMessage(ConsolidatedPayrollMessages.MonthInvalid);
        RuleFor(q => q.To)
            .Must((q, _) => Span(q) is not int span || span >= 1).WithMessage(ConsolidatedPayrollMessages.RangeBackwards)
            .Must((q, _) => Span(q) is not int span || span <= ConsolidatedPayrollLimits.MaxMonths).WithMessage(ConsolidatedPayrollMessages.RangeTooLong);
    }

    private static int? Span(GetConsolidatedPayrollQuery q) =>
        ConsolidatedPayroll.ParseMonth(q.From) is { } from && ConsolidatedPayroll.ParseMonth(q.To) is { } to ? ConsolidatedPayroll.MonthsBetween(from, to) : null;
}
