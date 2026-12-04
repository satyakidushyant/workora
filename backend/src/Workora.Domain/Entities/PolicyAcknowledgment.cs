using Workora.Domain.Common;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// An employee's record that they read a published version of a policy (FR-35.2).
/// </summary>
public class PolicyAcknowledgment : TenantEntity, ICompanyScoped
{
    /// <summary>The company it belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The policy.</summary>
    public int PolicyId { get; private set; }

    /// <summary>The version acknowledged.</summary>
    public int PolicyVersionId { get; private set; }

    /// <summary>The version acknowledged.</summary>
    public PolicyVersion PolicyVersion { get; private set; } = null!;

    /// <summary>The employee.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>The employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>When they acknowledged it.</summary>
    public DateTimeOffset AcknowledgedAt { get; private set; }

    /// <summary>Parameterless constructor for EF Core.</summary>
    private PolicyAcknowledgment() { }

    /// <summary>Records that <paramref name="employeeId"/> read the policy's current version.</summary>
    public static PolicyAcknowledgment Create(Policy policy, int employeeId, DateTimeOffset at)
    {
        if (policy.Status != Enums.PolicyStatus.Published) throw new DomainException(PolicyMessages.NotPublished);
        if (!policy.RequiresAcknowledgment) throw new DomainException(PolicyMessages.NoAcknowledgmentNeeded);
        var current = policy.Current!;
        return new PolicyAcknowledgment
        {
            CompanyId = policy.CompanyId,
            PolicyId = policy.Id,
            PolicyVersionId = current.Id,
            EmployeeId = employeeId,
            AcknowledgedAt = at.ToUniversalTime(),
            IsActive = true
        };
    }
}
