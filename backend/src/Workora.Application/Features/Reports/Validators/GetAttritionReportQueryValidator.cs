using FluentValidation;
using Workora.Application.Features.Reports.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Reports.Validators;

/// <summary>Validates <see cref="GetAttritionReportQuery"/>.</summary>
public sealed class GetAttritionReportQueryValidator : AbstractValidator<GetAttritionReportQuery>
{
    /// <summary>Initializes a new instance of the <see cref="GetAttritionReportQueryValidator"/> class.</summary>
    public GetAttritionReportQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(ReportLimits.MinYear, ReportLimits.MaxYear).When(x => x.Year.HasValue).WithMessage(ReportMessages.ChooseYear);
    }
}
