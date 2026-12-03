using FluentValidation;
using Workora.Application.Features.FinancialYears.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FinancialYears.Validators;

/// <summary>
/// Validator for <see cref="CloseFinancialYearCommand"/>.
/// </summary>
public class CloseFinancialYearCommandValidator : AbstractValidator<CloseFinancialYearCommand>
{
    /// <summary>
    /// Initializes validation rules for closing a financial year.
    /// </summary>
    public CloseFinancialYearCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(FinancialYearMessages.ValidFinancialYearIDIsRequired);
    }
}
