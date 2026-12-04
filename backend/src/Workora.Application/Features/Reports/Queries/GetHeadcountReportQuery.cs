using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>The headcount report; <paramref name="AllCompanies"/> combines every company of the caller.</summary>
public sealed record GetHeadcountReportQuery(bool AllCompanies = false) : IRequest<ApiResponse<HeadcountReportDto>>;
