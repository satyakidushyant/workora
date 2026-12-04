using FluentValidation;
using Workora.Application.Features.Reports.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Validators;

/// <summary>Validates <see cref="GetAttendanceReportQuery"/>.</summary>
public sealed class GetAttendanceReportQueryValidator : AbstractValidator<GetAttendanceReportQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetAttendanceReportQueryValidator"/> class.</summary>
    public GetAttendanceReportQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(ReportLimits.MinYear, ReportLimits.MaxYear).When(x => x.Year.HasValue).WithMessage(ReportMessages.ChooseYear);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue).WithMessage(ReportMessages.ChooseMonth);
    }
}
