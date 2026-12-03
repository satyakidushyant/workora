using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.FinancialYears.Commands;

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
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Valid financial year ID is required.");
    }
}
