using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands;

/// <summary>
/// Command to approve an attendance correction request.
/// </summary>
public record ApproveAttendanceCorrectionCommand(
    Guid Id,
    string? Remarks = null) : IRequest<ApiResponse<bool>>;
