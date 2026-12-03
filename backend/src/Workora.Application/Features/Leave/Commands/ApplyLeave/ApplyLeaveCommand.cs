using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands.ApplyLeave;

/// <summary>
/// Command to apply for leave. The server works out the number of days.
/// </summary>
/// <param name="LeaveTypeId">The leave type.</param>
/// <param name="StartDate">First day of leave.</param>
/// <param name="EndDate">Last day of leave.</param>
/// <param name="Reason">Why the leave is needed.</param>
/// <param name="HalfDay">True for a half day; start and end must be the same day.</param>
/// <param name="EmployeeId">Apply for another employee (needs leave.manage). Leave empty to apply for yourself.</param>
public record ApplyLeaveCommand(
    int LeaveTypeId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    bool HalfDay = false,
    int? EmployeeId = null) : IRequest<ApiResponse<LeaveRequestDto>>;
