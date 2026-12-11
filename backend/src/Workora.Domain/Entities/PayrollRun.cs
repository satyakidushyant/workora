using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a company-wide monthly payroll computation cycle.
/// </summary>
public class PayrollRun : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// Foreign key identifier for the parent company.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>
    /// The branch a regular run pays (FR-28.1), or null when it pays the whole company. Off-cycle runs are always company-wide.
    /// </summary>
    public int? BranchId { get; private set; }

    /// <summary>
    /// Navigation property to the branch, when the run pays one branch.
    /// </summary>
    public Branch? Branch { get; private set; }

    /// <summary>
    /// Calendar month (1-12).
    /// </summary>
    public int PeriodMonth { get; private set; }

    /// <summary>
    /// Calendar year (e.g., 2026).
    /// </summary>
    public int PeriodYear { get; private set; }

    /// <summary>
    /// Lifecycle processing status of the payroll run.
    /// </summary>
    public PayrollStatus Status { get; private set; } = PayrollStatus.Draft;

    /// <summary>
    /// Regular monthly payroll or off-cycle adjustment.
    /// </summary>
    public PayrollRunType RunType { get; private set; } = PayrollRunType.Regular;

    /// <summary>
    /// Why an off-cycle run was made (null for regular runs).
    /// </summary>
    public string? Reason { get; private set; }

    /// <summary>
    /// Total aggregate gross salary across all payslips.
    /// </summary>
    public decimal TotalGrossPay { get; private set; }

    /// <summary>
    /// Total aggregate deductions across all payslips.
    /// </summary>
    public decimal TotalDeductions { get; private set; }

    /// <summary>
    /// Total net disbursement payable.
    /// </summary>
    public decimal TotalNetPay { get; private set; }

    /// <summary>
    /// Timestamp when payroll was computed.
    /// </summary>
    public DateTimeOffset? ProcessedAt { get; private set; }

    /// <summary>
    /// User ID of the executive / finance officer who approved the payroll.
    /// </summary>
    public int? ApprovedBy { get; private set; }

    /// <summary>
    /// Timestamp when payroll was approved.
    /// </summary>
    public DateTimeOffset? ApprovedAt { get; private set; }

    /// <summary>
    /// Timestamp when funds were disbursed.
    /// </summary>
    public DateTimeOffset? DisbursedAt { get; private set; }

    /// <summary>
    /// The approval round (FR-28.3): signatures count only in the current round. Calculating the run again, sending it back or
    /// cancelling it starts a new round.
    /// </summary>
    public int ApprovalRound { get; private set; }

    private readonly List<Payslip> _payslips = new();
    /// <summary>
    /// Navigation collection of individual employee payslips.
    /// </summary>
    public IReadOnlyCollection<Payslip> Payslips => _payslips.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private PayrollRun() { }

    /// <summary>
    /// Creates a new PayrollRun cycle.
    /// </summary>
    /// <param name="companyId">The company.</param>
    /// <param name="periodMonth">The month (1-12).</param>
    /// <param name="periodYear">The year.</param>
    /// <param name="branchId">The branch the run pays, or null for the whole company.</param>
    /// <returns>The new draft run.</returns>
    public static PayrollRun Create(int companyId, int periodMonth, int periodYear, int? branchId = null)
    {
        return new PayrollRun
        {
            CompanyId = companyId,
            BranchId = branchId,
            PeriodMonth = periodMonth,
            PeriodYear = periodYear,
            Status = PayrollStatus.Draft,
            IsActive = true
        };
    }

    /// <summary>
    /// Adds generated payslips and recalculates aggregate totals.
    /// </summary>
    /// <summary>
    /// Starts an off-cycle adjustment run for a locked month.
    /// </summary>
    /// <param name="companyId">The company.</param>
    /// <param name="periodMonth">The month corrected.</param>
    /// <param name="periodYear">The year of that month.</param>
    /// <param name="reason">Why the correction is made.</param>
    /// <returns>The new run.</returns>
    public static PayrollRun CreateOffCycle(int companyId, int periodMonth, int periodYear, string reason)
    {
        var run = Create(companyId, periodMonth, periodYear);
        run.RunType = PayrollRunType.OffCycle;
        run.Reason = reason;
        return run;
    }

    /// <summary>
    /// True for an off-cycle adjustment run.
    /// </summary>
    public bool IsOffCycle => RunType == PayrollRunType.OffCycle;

    /// <summary>
    /// True when the run pays the whole company rather than one branch.
    /// </summary>
    public bool IsCompanyWide => BranchId == null;

    public void SetPayslips(IEnumerable<Payslip> payslips)
    {
        _payslips.Clear();
        _payslips.AddRange(payslips);

        TotalGrossPay = _payslips.Sum(p => p.GrossSalary);
        TotalDeductions = _payslips.Sum(p => p.TotalDeductions);
        TotalNetPay = _payslips.Sum(p => p.NetSalary);
        Status = PayrollStatus.Calculated;
        ProcessedAt = DateTimeOffset.UtcNow;
        ApprovedBy = null;
        ApprovedAt = null;
        ApprovalRound++;
    }

    /// <summary>
    /// True while the run can be (re)calculated: it is not approved or paid yet.
    /// </summary>
    public bool CanRecalculate => Status is PayrollStatus.Draft or PayrollStatus.Calculated or PayrollStatus.Cancelled;

    /// <summary>
    /// Cancels a run that has not been paid. A cancelled run can be calculated again for the same month.
    /// </summary>
    public void Cancel()
    {
        Status = PayrollStatus.Cancelled;
        ApprovedBy = null;
        ApprovedAt = null;
        ApprovalRound++;
    }

    /// <summary>
    /// Sends a calculated run back to the payroll team: its signatures stop counting and the chain starts over.
    /// </summary>
    public void SendBack()
    {
        ApprovalRound++;
    }

    /// <summary>
    /// Approves the calculated payroll run.
    /// </summary>
    public void Approve(int approvedByUserId)
    {
        Status = PayrollStatus.Approved;
        ApprovedBy = approvedByUserId;
        ApprovedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Marks the payroll run as disbursed and updates all child payslips.
    /// </summary>
    public void Disburse()
    {
        Status = PayrollStatus.Disbursed;
        DisbursedAt = DateTimeOffset.UtcNow;
        foreach (var payslip in _payslips)
        {
            payslip.MarkAsPaid(DisbursedAt.Value);
        }
    }
}
