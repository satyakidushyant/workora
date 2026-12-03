using FluentValidation;
using Workora.Application.Features.FinancialYears.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FinancialYears.Validators;

/// <summary>
/// Validator for <see cref="CreateFinancialYearCommand"/>.
/// </summary>
public class CreateFinancialYearCommandValidator : AbstractValidator<CreateFinancialYearCommand>
{
    /// <summary>
    /// Initializes validation rules for creating a financial year.
    /// </summary>
    public CreateFinancialYearCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50).WithMessage(FinancialYearMessages.NameIsRequiredAndCannotExceed);
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate).WithMessage(FinancialYearMessages.EndDateMustBeAfterStart);
    }
}
