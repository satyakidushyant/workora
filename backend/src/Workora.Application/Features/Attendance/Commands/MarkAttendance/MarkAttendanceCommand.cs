using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands.MarkAttendance;

/// <summary>
/// Sets an employee's attendance for one day (HR entry). Creates the record or overwrites the existing one.
/// </summary>
/// <param name="EmployeeId">The employee.</param>
/// <param name="Date">The attendance day.</param>
/// <param name="Status">Present, Late and Half day need a check-in; the other statuses take no times.</param>
/// <param name="CheckInTime">Check-in time.</param>
/// <param name="CheckOutTime">Check-out time.</param>
/// <param name="Remarks">Optional note.</param>
public record MarkAttendanceCommand(
    int EmployeeId,
    DateOnly Date,
    AttendanceStatus Status,
    DateTimeOffset? CheckInTime,
    DateTimeOffset? CheckOutTime,
    string? Remarks) : IRequest<ApiResponse<AttendanceRecordDto>>;
