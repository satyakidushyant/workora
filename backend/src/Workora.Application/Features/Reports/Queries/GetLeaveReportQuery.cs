using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>The leave report of <paramref name="Year"/> (this year when null).</summary>
public sealed record GetLeaveReportQuery(int? Year = null, bool AllCompanies = false) : IRequest<ApiResponse<LeaveReportDto>>;
