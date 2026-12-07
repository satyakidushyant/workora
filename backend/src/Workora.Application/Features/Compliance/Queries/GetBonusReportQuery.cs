using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>
/// Gets the active company's statutory bonus for a financial year at a rate.
/// </summary>
public record GetBonusReportQuery(int FinancialYearStart, decimal Rate) : IRequest<ApiResponse<BonusReportDto>>;
