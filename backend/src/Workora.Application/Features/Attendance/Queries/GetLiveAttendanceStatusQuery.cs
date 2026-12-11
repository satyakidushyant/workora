using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>
/// Query to retrieve live real-time attendance dashboard metrics.
/// </summary>
public record GetLiveAttendanceStatusQuery(Guid? CompanyId = null) : IRequest<ApiResponse<LiveAttendanceStatusDto>>;
