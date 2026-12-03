using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.FinancialYears.Commands;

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
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50).WithMessage("Name is required and cannot exceed 50 characters.");
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate).WithMessage("End date must be after start date.");
    }
}
