using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>A standard report as an Excel file, with the same choices as the report itself.</summary>
public sealed record ExportReportQuery(ReportKind Kind, int? Year = null, int? Month = null, int? Months = null, bool AllCompanies = false)
    : IRequest<ApiResponse<ReportFile>>;
