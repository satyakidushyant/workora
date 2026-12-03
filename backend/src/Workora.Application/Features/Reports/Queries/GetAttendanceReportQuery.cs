using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>
/// Query to generate daily attendance analytics.
/// </summary>
public record GetAttendanceReportQuery(int? CompanyId = null) : IRequest<ApiResponse<AttendanceReportDto>>;
