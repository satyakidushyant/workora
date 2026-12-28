using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A salary advance or loan to an employee, repaid in equal monthly instalments through payroll.
/// </summary>
public class LoanRecord : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Row version (PostgreSQL <c>xmin</c>); payroll cannot settle it while someone else changes it (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>Company of the employee.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Borrowing employee.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Borrowing employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Kind of loan.</summary>
    public LoanType LoanType { get; private set; }

    /// <summary>Amount lent.</summary>
    public decimal PrincipalAmount { get; private set; }

    /// <summary>Number of monthly instalments.</summary>
    public int TenureMonths { get; private set; }

    /// <summary>Instalment amount (the last one absorbs rounding).</summary>
    public decimal MonthlyEmi { get; private set; }

    /// <summary>Repaid so far.</summary>
    public decimal TotalRepaid { get; private set; }

    /// <summary>Still to repay.</summary>
    public decimal RemainingBalance { get; private set; }

    /// <summary>Requested date while pending; the date the money was paid out once approved.</summary>
    public DateOnly DisbursementDate { get; private set; }

    /// <summary>Current status.</summary>
    public LoanStatus Status { get; private set; }

    /// <summary>Why the employee needs it.</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>User who approved or rejected it.</summary>
    public int? ApprovedByUserId { get; private set; }

    /// <summary>When it was approved or rejected.</summary>
    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>HR user who checked it and sent it to finance.</summary>
    public int? HrReviewedByUserId { get; private set; }

    /// <summary>When HR sent it to finance.</summary>
    public DateTimeOffset? HrReviewedAt { get; private set; }

    /// <summary>HR's note for finance.</summary>
    public string? HrNote { get; private set; }

    /// <summary>True while it waits for HR or finance.</summary>
    public bool IsAwaitingDecision => Status is LoanStatus.PendingApproval or LoanStatus.HrReviewed;

    /// <summary>Why it was rejected.</summary>
    public string? RejectionReason { get; private set; }

    /// <summary>What was left when the loan was closed early: paid off in one go or written off.</summary>
    public decimal SettledAmount { get; private set; }

    /// <summary>How the loan was closed early; null when it ran its course or is still open.</summary>
    public LoanClosureKind? ClosureKind { get; private set; }

    /// <summary>The day it was closed early.</summary>
    public DateOnly? ClosedOn { get; private set; }

    /// <summary>User who closed it early.</summary>
    public int? ClosedByUserId { get; private set; }

    /// <summary>How it was settled (receipt, approval or reason for the write-off).</summary>
    public string? ClosureNote { get; private set; }

    private readonly List<LoanEmiSchedule> _emiSchedules = new();

    /// <summary>Repayment schedule, created on approval.</summary>
    public IReadOnlyCollection<LoanEmiSchedule> EmiSchedules => _emiSchedules.AsReadOnly();

    private LoanRecord() { } // EF Core

    /// <summary>
    /// Creates a loan request.
    /// </summary>
    public static LoanRecord Create(
        int companyId,
        int employeeId,
        LoanType loanType,
        decimal principalAmount,
        int tenureMonths,
        string reason,
        DateOnly requestedDate)
    {
        if (principalAmount <= 0)
            throw new DomainException(LoanMessages.LoanPrincipalAmountMustBeGreater);

        if (tenureMonths <= 0)
            throw new DomainException(LoanMessages.TenureMonthsMustBeAtLeast);

        return new LoanRecord
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            LoanType = loanType,
            PrincipalAmount = principalAmount,
            TenureMonths = tenureMonths,
            MonthlyEmi = Math.Round(principalAmount / tenureMonths, 2, MidpointRounding.AwayFromZero),
            TotalRepaid = 0,
            RemainingBalance = principalAmount,
            DisbursementDate = requestedDate,
            Status = LoanStatus.PendingApproval,
            Reason = reason,
            IsActive = true
        };
    }

    /// <summary>
    /// Approves the loan, records when it is paid out and builds the schedule: the first instalment falls due in the
    /// month after <paramref name="disbursementDate"/>, and the last one absorbs rounding.
    /// </summary>
    public void Approve(int approvedByUserId, DateOnly disbursementDate)
    {
        if (!IsAwaitingDecision)
            throw new DomainException(string.Format(LoanMessages.CannotApproveLoanInStatusFormat, Status));

        // Someone who does both steps (HR and finance) approves straight from the first step.
        if (Status == LoanStatus.PendingApproval)
            MarkHrReviewed(approvedByUserId, null);

        Status = LoanStatus.Active;
        ApprovedByUserId = approvedByUserId;
        ApprovedAt = DateTimeOffset.UtcNow;
        DisbursementDate = disbursementDate;

        _emiSchedules.Clear();
        var firstOfMonth = new DateOnly(disbursementDate.Year, disbursementDate.Month, 1);
        var remaining = PrincipalAmount;
        for (var i = 1; i <= TenureMonths; i++)
        {
            var emi = i == TenureMonths ? remaining : Math.Min(MonthlyEmi, remaining);
            remaining -= emi;
            var month = firstOfMonth.AddMonths(i);
            var due = new DateOnly(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
            _emiSchedules.Add(LoanEmiSchedule.Create(Id, i, due, emi, emi, 0));
        }
    }

    /// <summary>
    /// Rejects a pending loan.
    /// </summary>
    public void Reject(int rejectedByUserId, string rejectionReason)
    {
        if (!IsAwaitingDecision)
            throw new DomainException(string.Format(LoanMessages.CannotRejectLoanInStatusFormat, Status));

        Status = LoanStatus.Rejected;
        ApprovedByUserId = rejectedByUserId;
        ApprovedAt = DateTimeOffset.UtcNow;
        RejectionReason = rejectionReason;
    }

    /// <summary>
    /// The employee withdraws the request while it still waits for approval (FR-APPR.3).
    /// </summary>
    public void Withdraw()
    {
        if (!IsAwaitingDecision)
            throw new DomainException(LoanMessages.OnlyPendingLoanCanBeWithdrawn);

        Status = LoanStatus.Withdrawn;
    }

    /// <summary>
    /// HR has checked the request and sends it to finance (FR-25.5).
    /// </summary>
    public void SendToFinance(int reviewedByUserId, string? note)
    {
        if (Status != LoanStatus.PendingApproval)
            throw new DomainException(LoanMessages.NotWaitingForHr);

        MarkHrReviewed(reviewedByUserId, note);
        Status = LoanStatus.HrReviewed;
    }

    private void MarkHrReviewed(int userId, string? note)
    {
        HrReviewedByUserId = userId;
        HrReviewedAt = DateTimeOffset.UtcNow;
        HrNote = note;
    }

    /// <summary>
    /// Closes an active loan early: what is left is either paid off in one go or written off, and the instalments not
    /// yet recovered are marked settled so payroll no longer deducts them.
    /// </summary>
    public void Settle(LoanClosureKind kind, DateOnly settledOn, int closedByUserId, string note)
    {
        if (Status != LoanStatus.Active)
            throw new DomainException(string.Format(LoanMessages.CannotSettleLoanInStatusFormat, Status));

        SettledAmount += RemainingBalance;
        RemainingBalance = 0;
        Status = LoanStatus.Closed;
        ClosureKind = kind;
        ClosedOn = settledOn;
        ClosedByUserId = closedByUserId;
        ClosureNote = note;
        foreach (var instalment in _emiSchedules.Where(e => !e.IsPaid && e.SettledOn == null))
        {
            instalment.MarkAsSettled(settledOn);
        }
    }

    /// <summary>
    /// Records an instalment repaid through payroll. The loan closes when nothing is left.
    /// </summary>
    public void RecordRepayment(decimal amount)
    {
        TotalRepaid += amount;
        RemainingBalance = Math.Max(0, PrincipalAmount - TotalRepaid - SettledAmount);
        if (RemainingBalance == 0)
        {
            Status = LoanStatus.Closed;
        }
    }

    /// <summary>
    /// Undoes an instalment when the payroll that recovered it is cancelled.
    /// </summary>
    public void ReverseRepayment(decimal amount)
    {
        TotalRepaid = Math.Max(0, TotalRepaid - amount);
        RemainingBalance = Math.Max(0, PrincipalAmount - TotalRepaid - SettledAmount);
        if (Status == LoanStatus.Closed && RemainingBalance > 0)
        {
            Status = LoanStatus.Active;
        }
    }
}
