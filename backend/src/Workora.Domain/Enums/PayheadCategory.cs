namespace Workora.Domain.Enums;

/// <summary>The kind of pay a payhead stands for.</summary>
public enum PayheadCategory
{
    /// <summary>Paid every month at the same rate (HRA, conveyance).</summary>
    Fixed = 1,

    /// <summary>Changes from month to month (bonus, incentive).</summary>
    Variable = 2,

    /// <summary>Pays back what the employee spent (travel, telephone).</summary>
    Reimbursement = 3,

    /// <summary>Set by law (PF, ESI, professional tax, TDS).</summary>
    Statutory = 4
}
