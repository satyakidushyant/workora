using FluentValidation;
using Workora.Application.Features.Reports.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Validators;

/// <summary>Validates <see cref="GetPayrollReportQuery"/>.</summary>
public sealed class GetPayrollReportQueryValidator : AbstractValidator<GetPayrollReportQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetPayrollReportQueryValidator"/> class.</summary>
    public GetPayrollReportQueryValidator()
    {
        RuleFor(x => x.Months).InclusiveBetween(1, ReportLimits.MaxPayrollMonths).When(x => x.Months.HasValue).WithMessage(ReportMessages.ChooseMonths);
    }
}
