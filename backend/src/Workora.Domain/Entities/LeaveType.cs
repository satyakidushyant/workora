using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a category/type of leave (e.g. Annual Leave, Sick Leave, Unpaid Leave).
/// </summary>
public class LeaveType : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// Foreign key identifier for the parent company.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>
    /// Display name of the leave type.
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Unique code for the leave type (e.g. "AL", "SL", "ML", "UL").
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Annual default allocation quota in days.
    /// </summary>
    public decimal AnnualQuota { get; private set; }

    /// <summary>
    /// Indicates whether secondary HR approval is required after manager approval.
    /// </summary>
    public bool RequiresHrApproval { get; private set; }

    /// <summary>
    /// Indicates whether leave requests can exceed available balance (e.g. for unpaid leave).
    /// </summary>
    public bool AllowNegativeBalance { get; private set; }

    /// <summary>
    /// False for unpaid leave (loss of pay): payroll deducts its working days from the days paid.
    /// </summary>
    public bool IsPaid { get; private set; } = true;

    /// <summary>
    /// Whether the quota is credited at the start of the year or month by month.
    /// </summary>
    public LeaveAccrualMethod AccrualMethod { get; private set; } = LeaveAccrualMethod.Yearly;

    /// <summary>
    /// Most unused days carried into the next year (0: none carried).
    /// </summary>
    public decimal CarryForwardLimit { get; private set; }

    /// <summary>Whether unused days can be paid out on request.</summary>
    public bool IsEncashable { get; private set; }

    /// <summary>Most days an employee may encash in a year.</summary>
    public decimal EncashMaxDaysPerYear { get; private set; }

    /// <summary>Days that must stay in the balance after encashing.</summary>
    public decimal EncashMinBalance { get; private set; }

    /// <summary>
    /// Brief description of the leave type policy.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private LeaveType() { }

    /// <summary>
    /// Creates a new LeaveType instance.
    /// </summary>
    public static LeaveType Create(
        int companyId,
        string name,
        string code,
        decimal annualQuota,
        bool requiresHrApproval = false,
        bool allowNegativeBalance = false,
        string? description = null,
        bool isPaid = true)
    {
        return new LeaveType
        {
            CompanyId = companyId,
            Name = name,
            Code = code.ToUpperInvariant(),
            AnnualQuota = annualQuota,
            RequiresHrApproval = requiresHrApproval,
            AllowNegativeBalance = allowNegativeBalance,
            Description = description,
            IsPaid = isPaid,
            IsActive = true
        };
    }

    /// <summary>
    /// Updates the leave type definition.
    /// </summary>
    public void Update(
        string name,
        string code,
        decimal annualQuota,
        bool requiresHrApproval,
        bool allowNegativeBalance,
        string? description)
    {
        Name = name;
        Code = code.ToUpperInvariant();
        AnnualQuota = annualQuota;
        RequiresHrApproval = requiresHrApproval;
        AllowNegativeBalance = allowNegativeBalance;
        Description = description;
    }

    /// <summary>
    /// Marks the leave type paid, or unpaid (loss of pay).
    /// </summary>
    /// <param name="isPaid">Whether the leave is paid.</param>
    public void SetPaid(bool isPaid)
    {
        IsPaid = isPaid;
    }

    /// <summary>
    /// Sets how the quota is credited and how many unused days carry into the next year.
    /// </summary>
    /// <param name="accrualMethod">Yearly or monthly.</param>
    /// <param name="carryForwardLimit">Most days carried forward; 0 for none.</param>
    public void SetAccrualPolicy(LeaveAccrualMethod accrualMethod, decimal carryForwardLimit)
    {
        AccrualMethod = accrualMethod;
        CarryForwardLimit = Math.Max(0, carryForwardLimit);
    }

    /// <summary>Sets whether and how much of this leave can be encashed; switching it off clears the limits.</summary>
    public void SetEncashmentPolicy(bool isEncashable, decimal maxDaysPerYear, decimal minBalance)
    {
        IsEncashable = isEncashable;
        EncashMaxDaysPerYear = isEncashable ? Math.Max(0, maxDaysPerYear) : 0;
        EncashMinBalance = isEncashable ? Math.Max(0, minBalance) : 0;
    }
}
