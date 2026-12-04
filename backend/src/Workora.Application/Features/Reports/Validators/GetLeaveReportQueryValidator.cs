using FluentValidation;
using Workora.Application.Features.Reports.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Validators;

/// <summary>Validates <see cref="GetLeaveReportQuery"/>.</summary>
public sealed class GetLeaveReportQueryValidator : AbstractValidator<GetLeaveReportQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetLeaveReportQueryValidator"/> class.</summary>
    public GetLeaveReportQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(ReportLimits.MinYear, ReportLimits.MaxYear).When(x => x.Year.HasValue).WithMessage(ReportMessages.ChooseYear);
    }
}
