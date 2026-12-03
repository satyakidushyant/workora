using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Commands;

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
