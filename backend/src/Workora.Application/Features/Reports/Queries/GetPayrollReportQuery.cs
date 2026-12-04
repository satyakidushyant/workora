using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>Payroll cost of the last <paramref name="Months"/> months (12 when null).</summary>
public sealed record GetPayrollReportQuery(int? Months = null, bool AllCompanies = false) : IRequest<ApiResponse<PayrollReportDto>>;
