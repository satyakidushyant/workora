using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.Queries;

namespace Workora.Application.Features.Compliance.Validators;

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
