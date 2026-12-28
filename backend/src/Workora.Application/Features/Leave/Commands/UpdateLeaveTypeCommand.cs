using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands;

/// <summary>
/// Command to update an existing leave type definition.
/// </summary>
public record UpdateLeaveTypeCommand(
    Guid Id,
    string Name,
    string Code,
    decimal AnnualQuota,
    bool RequiresHrApproval,
    bool AllowNegativeBalance,
    string? Description,
    bool IsActive = true,
    bool? IsPaid = null,
    LeaveAccrualMethod? AccrualMethod = null,
    decimal? CarryForwardLimit = null,
    bool? IsEncashable = null,
    decimal? EncashMaxDaysPerYear = null,
    decimal? EncashMinBalance = null) : IRequest<ApiResponse<LeaveTypeDto>>;
