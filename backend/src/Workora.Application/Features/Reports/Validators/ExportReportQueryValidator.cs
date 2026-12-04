using FluentValidation;
using Workora.Application.Features.Reports.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Validators;

/// <summary>Validates <see cref="ExportReportQuery"/>.</summary>
public sealed class ExportReportQueryValidator : AbstractValidator<ExportReportQuery>
{
    /// <summary>Initializes a new instance of the <see cref="ExportReportQueryValidator"/> class.</summary>
    public ExportReportQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum().WithMessage(ReportMessages.ChooseReport);
        RuleFor(x => x.Year).InclusiveBetween(ReportLimits.MinYear, ReportLimits.MaxYear).When(x => x.Year.HasValue).WithMessage(ReportMessages.ChooseYear);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue).WithMessage(ReportMessages.ChooseMonth);
        RuleFor(x => x.Months).InclusiveBetween(1, ReportLimits.MaxPayrollMonths).When(x => x.Months.HasValue).WithMessage(ReportMessages.ChooseMonths);
    }
}
