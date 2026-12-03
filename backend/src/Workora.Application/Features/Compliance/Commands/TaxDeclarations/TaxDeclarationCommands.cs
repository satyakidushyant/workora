using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Commands.TaxDeclarations;

/// <summary>
/// The signed-in employee submits (or resubmits) their investment declaration for a tax year.
/// </summary>
public record SubmitMyTaxDeclarationCommand(
    int FinancialYearStart,
    TaxRegime Regime,
    decimal Section80C,
    decimal Section80D,
    decimal RentPaidAnnual,
    decimal HomeLoanInterest,
    decimal OtherDeductions) : IRequest<ApiResponse<TaxDeclarationDto>>;

/// <summary>
/// HR verifies a declaration or sends it back to the employee.
/// </summary>
public record ReviewTaxDeclarationCommand(int Id, bool Accept, string? Comments) : IRequest<ApiResponse<TaxDeclarationDto>>;

/// <summary>
/// Body of the verify and reject endpoints.
/// </summary>
public record ReviewTaxDeclarationRequest(string? Comments);

/// <summary>
/// Limits on declared amounts.
/// </summary>
public static class TaxDeclarationLimits
{
    /// <summary>Section 80C cap per year.</summary>
    public const decimal Section80C = 150000m;

    /// <summary>Section 80D cap per year (self, family and senior-citizen parents).</summary>
    public const decimal Section80D = 100000m;

    /// <summary>Interest on a self-occupied home loan, section 24(b).</summary>
    public const decimal HomeLoanInterest = 200000m;

    /// <summary>Upper bound for rent and other amounts, to catch typing mistakes.</summary>
    public const decimal Other = 10000000m;
}

/// <summary>
/// Validates <see cref="SubmitMyTaxDeclarationCommand"/>.
/// </summary>
public class SubmitMyTaxDeclarationCommandValidator : AbstractValidator<SubmitMyTaxDeclarationCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public SubmitMyTaxDeclarationCommandValidator()
    {
        RuleFor(x => x.FinancialYearStart).InclusiveBetween(2000, 2100).WithMessage("Choose a financial year.");
        RuleFor(x => x.Regime).IsInEnum().WithMessage("Choose a tax regime.");
        RuleFor(x => x.Section80C).InclusiveBetween(0, TaxDeclarationLimits.Section80C)
            .WithMessage("Section 80C can be from 0 to 1,50,000.");
        RuleFor(x => x.Section80D).InclusiveBetween(0, TaxDeclarationLimits.Section80D)
            .WithMessage("Section 80D can be from 0 to 1,00,000.");
        RuleFor(x => x.HomeLoanInterest).InclusiveBetween(0, TaxDeclarationLimits.HomeLoanInterest)
            .WithMessage("Home loan interest can be from 0 to 2,00,000.");
        RuleFor(x => x.RentPaidAnnual).InclusiveBetween(0, TaxDeclarationLimits.Other)
            .WithMessage("Enter the rent you pay in the year.");
        RuleFor(x => x.OtherDeductions).InclusiveBetween(0, TaxDeclarationLimits.Other)
            .WithMessage("Enter a valid amount.");
    }
}

/// <summary>
/// Validates <see cref="ReviewTaxDeclarationCommand"/>.
/// </summary>
public class ReviewTaxDeclarationCommandValidator : AbstractValidator<ReviewTaxDeclarationCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public ReviewTaxDeclarationCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Comments).MaximumLength(500).WithMessage("Keep the comment under 500 characters.");
        RuleFor(x => x.Comments).NotEmpty().When(x => !x.Accept)
            .WithMessage("Add a comment explaining what the employee needs to fix.");
    }
}
