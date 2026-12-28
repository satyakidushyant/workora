using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands;

/// <summary>The signed-in employee asks to encash days of a leave type from this year's balance.</summary>
public record AskLeaveEncashmentCommand(Guid LeaveTypeId, decimal Days, string? Reason) : IRequest<ApiResponse<LeaveEncashmentDto>>;

/// <summary>HR approves a pending encashment; the days are used and paid with the next payroll.</summary>
public record ApproveLeaveEncashmentCommand(Guid Id, string? Note) : IRequest<ApiResponse<LeaveEncashmentDto>>;

/// <summary>HR rejects a pending encashment; the days go back to the balance.</summary>
public record RejectLeaveEncashmentCommand(Guid Id, string? Note) : IRequest<ApiResponse<LeaveEncashmentDto>>;

/// <summary>The employee withdraws their pending encashment.</summary>
public record CancelLeaveEncashmentCommand(Guid Id) : IRequest<ApiResponse<LeaveEncashmentDto>>;
