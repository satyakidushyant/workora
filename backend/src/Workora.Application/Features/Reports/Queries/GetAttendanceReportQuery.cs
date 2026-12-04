using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>The attendance report of a month (this month when null).</summary>
public sealed record GetAttendanceReportQuery(int? Year = null, int? Month = null, bool AllCompanies = false) : IRequest<ApiResponse<AttendanceReportDto>>;
