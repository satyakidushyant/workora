using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>
/// Query to compute monthly attendance summary for an employee.
/// </summary>
public record GetAttendanceSummaryQuery(
    Guid EmployeeId,
    int Month,
    int Year) : IRequest<ApiResponse<AttendanceSummaryDto>>;
