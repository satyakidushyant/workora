using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Entities;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>
/// Gets the signed-in employee's declaration for a tax year (the current one by default).
/// </summary>
public record GetMyTaxDeclarationQuery(int? FinancialYear) : IRequest<ApiResponse<MyTaxDeclarationDto>>;
