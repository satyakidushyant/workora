using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands;

/// <summary>
/// Command to request a correction to an existing attendance record.
/// </summary>
public record RequestAttendanceCorrectionCommand(
    int AttendanceRecordId,
    DateTimeOffset? RequestedCheckInTime,
    DateTimeOffset? RequestedCheckOutTime,
    string Reason) : IRequest<ApiResponse<bool>>;
