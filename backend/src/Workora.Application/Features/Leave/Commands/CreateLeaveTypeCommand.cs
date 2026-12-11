using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands;

/// <summary>
/// Command to configure a new leave type.
/// </summary>
public record CreateLeaveTypeCommand(
    Guid CompanyId,
    string Name,
    string Code,
    decimal AnnualQuota,
    bool RequiresHrApproval,
    bool AllowNegativeBalance,
    string? Description,
    bool IsPaid = true,
    LeaveAccrualMethod AccrualMethod = LeaveAccrualMethod.Yearly,
    decimal CarryForwardLimit = 0,
    bool IsEncashable = false,
    decimal EncashMaxDaysPerYear = 0,
    decimal EncashMinBalance = 0) : IRequest<ApiResponse<LeaveTypeDto>>;
