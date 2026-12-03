using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Expenses;

/// <summary>
/// An expense claim, with what the signed-in user may do with it.
/// </summary>
public record ExpenseClaimDto(
    int Id,
    int EmployeeId,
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
    int? PayrollRunId,
    DateTimeOffset CreatedAt,
    bool CanManagerApprove,
    bool CanFinanceApprove,
    bool CanReject)
{
    /// <summary>Maps a claim for the given reviewer.</summary>
    public static ExpenseClaimDto From(ExpenseClaim c, ExpenseReviewer? reviewer)
    {
        var actions = reviewer?.ActionsFor(c) ?? default;
        return new ExpenseClaimDto(
            c.Id,
            c.EmployeeId,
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
            c.PayrollRunId,
            c.CreatedAt,
            actions.ManagerApprove,
            actions.FinanceApprove,
            actions.Reject);
    }
}

/// <summary>
/// A receipt file read back from storage.
/// </summary>
public sealed record ReceiptFile(Stream Content, string FileName, string ContentType);

/// <summary>
/// A file uploaded with a request.
/// </summary>
public sealed record UploadedFile(Stream Content, string FileName, string ContentType, long Length);
