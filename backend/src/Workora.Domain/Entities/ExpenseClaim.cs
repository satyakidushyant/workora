using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// An employee's claim for a work expense, reimbursed through payroll once approved.
/// </summary>
public class ExpenseClaim : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Row version (PostgreSQL <c>xmin</c>); payroll cannot settle it while someone else changes it (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>Company of the employee.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Claiming employee.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Claiming employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Kind of expense.</summary>
    public ExpenseCategory Category { get; private set; }

    /// <summary>When the money was spent.</summary>
    public DateOnly ExpenseDate { get; private set; }

    /// <summary>Amount claimed.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Where it was spent.</summary>
    public string? MerchantName { get; private set; }

    /// <summary>What it was for.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Storage id of the receipt file (empty when none).</summary>
    public string ReceiptUrl { get; private set; } = string.Empty;

    /// <summary>Original name of the receipt file.</summary>
    public string? ReceiptFileName { get; private set; }

    /// <summary>Content type of the receipt file.</summary>
    public string? ReceiptContentType { get; private set; }

    /// <summary>Current status.</summary>
    public ExpenseStatus Status { get; private set; }

    /// <summary>Manager who approved it.</summary>
    public int? ManagerApprovedByUserId { get; private set; }

    /// <summary>When the manager approved it.</summary>
    public DateTimeOffset? ManagerApprovedAt { get; private set; }

    /// <summary>Finance user who approved it for payment.</summary>
    public int? FinanceApprovedByUserId { get; private set; }

    /// <summary>When finance approved it.</summary>
    public DateTimeOffset? FinanceApprovedAt { get; private set; }

    /// <summary>Why it was rejected.</summary>
    public string? RejectionReason { get; private set; }

    /// <summary>Payroll run that paid it.</summary>
    public int? PayrollRunId { get; private set; }

    /// <summary>True when a receipt is attached.</summary>
    public bool HasReceipt => !string.IsNullOrEmpty(ReceiptUrl);

    /// <summary>Gets the month (its first day) a travel-allowance claim is for; null for other claims (FR-27.3).</summary>
    public DateOnly? TravelMonth { get; private set; }

    /// <summary>Gets the kilometres a travel-allowance claim pays for.</summary>
    public decimal? TravelKm { get; private set; }

    /// <summary>Gets the rate per km a travel-allowance claim was worked out at.</summary>
    public decimal? TravelRatePerKm { get; private set; }

    private ExpenseClaim() { } // EF Core

    /// <summary>
    /// Creates a submitted claim.
    /// </summary>
    public static ExpenseClaim Create(
        int companyId,
        int employeeId,
        ExpenseCategory category,
        DateOnly expenseDate,
        decimal amount,
        string? merchantName,
        string description)
    {
        if (amount <= 0)
            throw new DomainException(ExpenseMessages.ExpenseAmountMustBeGreaterThan);

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException(ExpenseMessages.ExpenseDescriptionIsRequired);

        return new ExpenseClaim
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            Category = category,
            ExpenseDate = expenseDate,
            Amount = amount,
            MerchantName = string.IsNullOrWhiteSpace(merchantName) ? null : merchantName.Trim(),
            Description = description.Trim(),
            Status = ExpenseStatus.Submitted,
            IsActive = true
        };
    }

    /// <summary>
    /// Creates a submitted travel-allowance claim for a month's kilometres to client visits, dated the month's last day.
    /// </summary>
    public static ExpenseClaim CreateTravelAllowance(int companyId, int employeeId, DateOnly month, decimal km, decimal ratePerKm, decimal amount,
        string description)
    {
        var first = new DateOnly(month.Year, month.Month, 1);
        var claim = Create(companyId, employeeId, ExpenseCategory.Travel, first.AddMonths(1).AddDays(-1), amount, null, description);
        claim.TravelMonth = first;
        claim.TravelKm = km;
        claim.TravelRatePerKm = ratePerKm;
        return claim;
    }

    /// <summary>
    /// Attaches (or replaces) the receipt file.
    /// </summary>
    public void AttachReceipt(string storageId, string fileName, string contentType)
    {
        ReceiptUrl = storageId;
        ReceiptFileName = fileName;
        ReceiptContentType = contentType;
    }

    /// <summary>
    /// The reporting manager approves the claim.
    /// </summary>
    public void ApproveByManager(int managerUserId)
    {
        if (Status != ExpenseStatus.Submitted)
            throw new DomainException(string.Format(ExpenseMessages.CannotApproveExpenseInStatusFormat, Status));

        Status = ExpenseStatus.ManagerApproved;
        ManagerApprovedByUserId = managerUserId;
        ManagerApprovedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Finance approves the claim for payment (with or without a manager's approval first).
    /// </summary>
    public void ApproveByFinance(int financeUserId)
    {
        if (Status != ExpenseStatus.ManagerApproved && Status != ExpenseStatus.Submitted)
            throw new DomainException(string.Format(ExpenseMessages.CannotApproveExpenseInStatusFormat, Status));

        Status = ExpenseStatus.FinanceApproved;
        FinanceApprovedByUserId = financeUserId;
        FinanceApprovedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Whether the claim still waits for a decision, so its owner may withdraw it.</summary>
    public bool IsPending => Status is ExpenseStatus.Submitted or ExpenseStatus.ManagerApproved;

    /// <summary>Whether the claim ended without being paid (rejected or withdrawn).</summary>
    public bool IsClosedUnpaid => Status is ExpenseStatus.Rejected or ExpenseStatus.Withdrawn;

    /// <summary>
    /// The employee withdraws the claim while it still waits for a decision (FR-APPR.3).
    /// </summary>
    public void Withdraw()
    {
        if (!IsPending)
            throw new DomainException(ExpenseMessages.OnlyPendingClaimCanBeWithdrawn);

        Status = ExpenseStatus.Withdrawn;
    }

    /// <summary>
    /// Rejects the claim before it is paid.
    /// </summary>
    public void Reject(string reason)
    {
        if (Status is ExpenseStatus.Reimbursed or ExpenseStatus.Rejected or ExpenseStatus.Withdrawn)
            throw new DomainException(string.Format(ExpenseMessages.CannotRejectExpenseInStatusFormat, Status));

        Status = ExpenseStatus.Rejected;
        RejectionReason = reason;
    }

    /// <summary>
    /// Marks the claim as paid by a payroll run.
    /// </summary>
    public void MarkAsReimbursed(int payrollRunId)
    {
        Status = ExpenseStatus.Reimbursed;
        PayrollRunId = payrollRunId;
    }

    /// <summary>
    /// Makes the claim payable again (its payroll was cancelled).
    /// </summary>
    public void UndoReimbursement()
    {
        Status = ExpenseStatus.FinanceApproved;
        PayrollRunId = null;
    }
}
