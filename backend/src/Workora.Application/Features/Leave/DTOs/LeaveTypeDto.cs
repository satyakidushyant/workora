using Workora.Domain.Enums;

namespace Workora.Application.Features.Leave.DTOs;

/// <summary>
/// Data transfer object representing a leave type policy.
/// </summary>
public class LeaveTypeDto
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public decimal AnnualQuota { get; set; }
    public bool RequiresHrApproval { get; set; }
    public bool AllowNegativeBalance { get; set; }

    /// <summary>
    /// False for unpaid leave (loss of pay).
    /// </summary>
    public bool IsPaid { get; set; } = true;

    /// <summary>
    /// Whether the quota is credited yearly or monthly.
    /// </summary>
    public LeaveAccrualMethod AccrualMethod { get; set; } = LeaveAccrualMethod.Yearly;

    /// <summary>
    /// Most unused days carried into the next year (0: none).
    /// </summary>
    public decimal CarryForwardLimit { get; set; }

    /// <summary>Whether unused days can be paid out on request.</summary>
    public bool IsEncashable { get; set; }

    /// <summary>Most days an employee may encash in a year.</summary>
    public decimal EncashMaxDaysPerYear { get; set; }

    /// <summary>Days that must stay in the balance after encashing.</summary>
    public decimal EncashMinBalance { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
