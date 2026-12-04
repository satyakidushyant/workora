using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>The attrition report of <paramref name="Year"/> (this year when null).</summary>
public sealed record GetAttritionReportQuery(int? Year = null, bool AllCompanies = false) : IRequest<ApiResponse<AttritionReportDto>>;
