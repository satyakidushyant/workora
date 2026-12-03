using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands.SetLeaveAllocation;

/// <summary>
/// Sets how many days of a leave type an employee gets in a year.
/// </summary>
public record SetLeaveAllocationCommand(
    int EmployeeId,
    int LeaveTypeId,
    int Year,
    decimal AllocatedDays) : IRequest<ApiResponse<LeaveBalanceDto>>;
