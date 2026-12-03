using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Expenses.Common;

/// <summary>
/// Who is looking at claims and what they may do. Managers act on their direct reports' submitted claims; finance
/// acts on any claim not yet paid. Nobody acts on their own claim.
/// </summary>
public sealed record ExpenseReviewer(int? EmployeeId, bool IsFinance, bool CanApprove)
{
    /// <summary>True when the claim is visible to this reviewer.</summary>
    public bool CanSee(ExpenseClaim claim) =>
        IsFinance || claim.EmployeeId == EmployeeId || (EmployeeId.HasValue && claim.Employee?.ManagerId == EmployeeId);

    /// <summary>What the reviewer may do with the claim.</summary>
    public (bool ManagerApprove, bool FinanceApprove, bool Reject) ActionsFor(ExpenseClaim claim)
    {
        if (claim.EmployeeId == EmployeeId)
        {
            return (false, false, false);
        }

        var isManager = CanApprove && EmployeeId.HasValue && claim.Employee?.ManagerId == EmployeeId;
        var managerApprove = isManager && claim.Status == ExpenseStatus.Submitted;
        var financeApprove = IsFinance && claim.Status is ExpenseStatus.Submitted or ExpenseStatus.ManagerApproved;
        var reject = (isManager && claim.Status == ExpenseStatus.Submitted)
            || (IsFinance && claim.Status is ExpenseStatus.Submitted or ExpenseStatus.ManagerApproved or ExpenseStatus.FinanceApproved);
        return (managerApprove, financeApprove, reject);
    }
}
