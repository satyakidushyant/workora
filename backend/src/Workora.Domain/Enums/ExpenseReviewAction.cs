namespace Workora.Domain.Enums;

/// <summary>What a reviewer does with a claim.</summary>
public enum ExpenseReviewAction
{
    /// <summary>The reporting manager approves.</summary>
    ManagerApprove = 1,

    /// <summary>Finance approves for payment.</summary>
    FinanceApprove = 2,

    /// <summary>Rejected with a reason.</summary>
    Reject = 3
}
