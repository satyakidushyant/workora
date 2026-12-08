namespace Workora.Domain.Enums;

/// <summary>A step taken on a payroll run in its approval chain.</summary>
public enum PayrollApprovalAction
{
    /// <summary>A level signed the run.</summary>
    Approved = 1,

    /// <summary>The run was sent back with a reason; its signatures stopped counting.</summary>
    SentBack = 2
}
