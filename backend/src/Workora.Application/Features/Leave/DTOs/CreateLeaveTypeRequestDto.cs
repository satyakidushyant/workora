using Workora.Domain.Enums;

namespace Workora.Application.Features.Leave.DTOs;

/// <summary>
/// Request payload for creating a leave type.
/// </summary>
public record CreateLeaveTypeRequestDto(
    Guid CompanyId,
    string Name,
    string Code,
    decimal AnnualQuota,
    bool RequiresHrApproval,
    bool AllowNegativeBalance,
    string? Description,
    bool IsPaid = true,
    LeaveAccrualMethod AccrualMethod = LeaveAccrualMethod.Yearly,
    decimal CarryForwardLimit = 0);
