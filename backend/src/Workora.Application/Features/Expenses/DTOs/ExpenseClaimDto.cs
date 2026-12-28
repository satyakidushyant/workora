using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Expenses.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Expenses.DTOs;

/// <summary>
/// An expense claim, with what the signed-in user may do with it.
/// </summary>
public record ExpenseClaimDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    ExpenseCategory Category,
    DateOnly ExpenseDate,
    decimal Amount,
    string? MerchantName,
    string Description,
    bool HasReceipt,
    string? ReceiptFileName,
    ExpenseStatus Status,
    DateTimeOffset? ManagerApprovedAt,
    DateTimeOffset? FinanceApprovedAt,
    string? RejectionReason,
    Guid? PayrollRunId,
    DateTimeOffset CreatedAt,
    bool CanManagerApprove,
    bool CanFinanceApprove,
    bool CanReject)
{
    /// <summary>Maps claims for the given reviewer; null for the employee's own view.</summary>
    public static async Task<IReadOnlyList<ExpenseClaimDto>> FromAsync(IReadOnlyCollection<ExpenseClaim> claims, ExpenseReviewer? reviewer, IEntityIdResolver ids,
        CancellationToken cancellationToken)
    {
        var runs = await ids.FindRunUuidsAsync(claims.Select(c => c.PayrollRunId), cancellationToken);
        return claims.Select(c => Map(c, reviewer, runs)).ToList();
    }

    /// <summary>Maps a claim for the given reviewer; null for the employee's own view.</summary>
    public static async Task<ExpenseClaimDto> FromAsync(ExpenseClaim claim, ExpenseReviewer? reviewer, IEntityIdResolver ids, CancellationToken cancellationToken) =>
        (await FromAsync([claim], reviewer, ids, cancellationToken))[0];

    private static ExpenseClaimDto Map(ExpenseClaim c, ExpenseReviewer? reviewer, IReadOnlyDictionary<int, Guid> runs)
    {
        var actions = reviewer?.ActionsFor(c) ?? default;
        return new ExpenseClaimDto(
            c.Uuid,
            c.Employee?.Uuid ?? Guid.Empty,
            c.Employee?.EmployeeCode ?? string.Empty,
            c.Employee != null ? $"{c.Employee.FirstName} {c.Employee.LastName}".Trim() : string.Empty,
            c.Category,
            c.ExpenseDate,
            c.Amount,
            c.MerchantName,
            c.Description,
            c.HasReceipt,
            c.ReceiptFileName,
            c.Status,
            c.ManagerApprovedAt,
            c.FinanceApprovedAt,
            c.RejectionReason,
            runs.PaidBy(c.PayrollRunId),
            c.CreatedAt,
            actions.ManagerApprove,
            actions.FinanceApprove,
            actions.Reject);
    }
}
