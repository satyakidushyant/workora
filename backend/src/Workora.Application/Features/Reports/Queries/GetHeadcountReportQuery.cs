using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>
/// Query to generate headcount growth and turnover analytics.
/// </summary>
public record GetHeadcountReportQuery(int? CompanyId = null) : IRequest<ApiResponse<HeadcountReportDto>>;
