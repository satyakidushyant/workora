using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands;

/// <summary>
/// The signed-in employee withdraws an attendance correction request while it still waits for a decision (FR-APPR.3).
/// </summary>
/// <param name="Id">The request ID; it must be the employee's own.</param>
public sealed record WithdrawAttendanceCorrectionCommand(Guid Id) : IRequest<ApiResponse<bool>>;
