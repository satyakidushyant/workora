using FluentValidation;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.Queries;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Compliance.Validators;

/// <summary>
/// Validates the date of <see cref="GetGratuityReportQuery"/>.
/// </summary>
public class GetGratuityReportQueryValidator : AbstractValidator<GetGratuityReportQuery>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public GetGratuityReportQueryValidator()
    {
        RuleFor(x => x.AsOf).Must(d => d == null || d.Value.Year is >= 2000 and <= 2100).WithMessage(ComplianceMessages.ChooseDate);
    }
}

/// <summary>
/// Validates the year and rate of <see cref="GetBonusReportQuery"/>.
/// </summary>
public class GetBonusReportQueryValidator : AbstractValidator<GetBonusReportQuery>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public GetBonusReportQueryValidator()
    {
        RuleFor(x => x.FinancialYearStart).InclusiveBetween(2000, 2100).WithMessage(ComplianceMessages.ChooseFinancialYear);
        RuleFor(x => x.Rate).InclusiveBetween(BonusRules.MinRate, BonusRules.MaxRate).WithMessage(ComplianceMessages.BonusRateRange);
    }
}
