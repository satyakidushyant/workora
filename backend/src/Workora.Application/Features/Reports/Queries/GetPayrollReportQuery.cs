using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>
/// Query to generate payroll expense history analytics.
/// </summary>
public record GetPayrollReportQuery(int? CompanyId = null) : IRequest<ApiResponse<PayrollReportDto>>;
