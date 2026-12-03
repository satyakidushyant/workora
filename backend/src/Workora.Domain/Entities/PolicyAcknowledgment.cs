using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Audit record of an employee acknowledging a corporate policy.
/// </summary>
public class PolicyAcknowledgment : TenantEntity
{
    /// <summary>
    /// Foreign key identifier for the policy.
    /// </summary>
    public int PolicyId { get; private set; }

    /// <summary>
    /// Navigation property to the policy.
    /// </summary>
    public Policy Policy { get; private set; } = null!;

    /// <summary>
    /// Foreign key identifier for the acknowledging employee.
    /// </summary>
    public int EmployeeId { get; private set; }

    /// <summary>
    /// Navigation property to the employee.
    /// </summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>
    /// Timestamp when acknowledgment was recorded.
    /// </summary>
    public DateTimeOffset AcknowledgedAt { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private PolicyAcknowledgment() { }

    /// <summary>
    /// Creates a new PolicyAcknowledgment record.
    /// </summary>
    public static PolicyAcknowledgment Create(int policyId, int employeeId)
    {
        return new PolicyAcknowledgment
        {
            PolicyId = policyId,
            EmployeeId = employeeId,
            AcknowledgedAt = DateTimeOffset.UtcNow,
            IsActive = true
        };
    }
}
