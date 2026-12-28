using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands;

/// <summary>
/// Command to reject an attendance correction request.
/// </summary>
public record RejectAttendanceCorrectionCommand(
    Guid Id,
    string? Remarks = null) : IRequest<ApiResponse<bool>>;
