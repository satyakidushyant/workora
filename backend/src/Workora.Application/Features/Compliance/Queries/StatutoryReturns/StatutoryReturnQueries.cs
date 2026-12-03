using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries.StatutoryReturns;

/// <summary>
/// Which monthly file to produce.
/// </summary>
public enum StatutoryReturnKind
{
    /// <summary>EPF electronic challan cum return (ECR) text file.</summary>
    EpfEcr = 1,

    /// <summary>ESIC monthly contribution upload (CSV).</summary>
    EsicMonthly = 2,

    /// <summary>Professional tax register (CSV).</summary>
    ProfessionalTax = 3
}

/// <summary>
/// Gets the month's statutory dues from the company's approved payroll.
/// </summary>
public record GetStatutoryReportQuery(int Month, int Year, int? CompanyId) : IRequest<ApiResponse<StatutoryReportDto>>;

/// <summary>
/// Builds a monthly statutory return file from the company's approved payroll.
/// </summary>
public record ExportStatutoryReturnQuery(StatutoryReturnKind Kind, int Month, int Year, int? CompanyId) : IRequest<ApiResponse<StatutoryExportFileDto>>;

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
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Choose a month.");
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Choose a year.");
    }
}

/// <summary>
/// Validates the period of <see cref="ExportStatutoryReturnQuery"/>.
/// </summary>
public class ExportStatutoryReturnQueryValidator : AbstractValidator<ExportStatutoryReturnQuery>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public ExportStatutoryReturnQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("Choose a month.");
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("Choose a year.");
    }
}
