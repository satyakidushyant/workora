using FluentValidation;
using Workora.Application.Features.Compliance.Queries;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Compliance.Validators;

/// <summary>
/// Validates the period of <see cref="GetStatutoryReportQuery"/>.
/// </summary>
public class GetStatutoryReportQueryValidator : AbstractValidator<GetStatutoryReportQuery>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public GetStatutoryReportQueryValidator()
    {
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage(ComplianceMessages.ChooseMonth);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage(ComplianceMessages.ChooseYear);
    }
}
