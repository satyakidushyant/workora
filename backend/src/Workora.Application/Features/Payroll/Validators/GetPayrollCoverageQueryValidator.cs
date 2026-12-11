using FluentValidation;
using Workora.Application.Features.Payroll.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Validators;

/// <summary>Checks the month of <see cref="GetPayrollCoverageQuery"/>.</summary>
public sealed class GetPayrollCoverageQueryValidator : AbstractValidator<GetPayrollCoverageQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetPayrollCoverageQueryValidator"/> class.</summary>
    public GetPayrollCoverageQueryValidator()
    {
        RuleFor(q => q.Month).InclusiveBetween(1, 12).WithMessage(PayrollMessages.MonthMustBeBetween1And);
        RuleFor(q => q.Year).InclusiveBetween(PayrollRunLimits.MinYear, PayrollRunLimits.MaxYear).WithMessage(PayrollMessages.ValidYearIsRequired);
    }
}
