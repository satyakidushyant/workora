using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>An employee's request to be paid for unused leave days instead of taking them.</summary>
public class LeaveEncashment : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Row version (PostgreSQL <c>xmin</c>); payroll cannot settle it while someone else changes it (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>The employee's company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Who asked.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Who asked.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>The leave encashed.</summary>
    public int LeaveTypeId { get; private set; }

    /// <summary>The leave encashed.</summary>
    public LeaveType LeaveType { get; private set; } = null!;

    /// <summary>The leave year whose balance it comes from.</summary>
    public int Year { get; private set; }

    /// <summary>Days encashed (whole or half).</summary>
    public decimal Days { get; private set; }

    /// <summary>Why, if the employee said.</summary>
    public string? Reason { get; private set; }

    /// <summary>Where it stands.</summary>
    public LeaveEncashmentStatus Status { get; private set; }

    /// <summary>When it was asked.</summary>
    public DateTimeOffset RequestedAt { get; private set; }

    /// <summary>Who decided or withdrew it, as shown then.</summary>
    public string? DecidedByName { get; private set; }

    /// <summary>When it was decided or withdrawn.</summary>
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>HR's note.</summary>
    public string? DecisionNote { get; private set; }

    /// <summary>The payroll run that paid it.</summary>
    public int? PayrollRunId { get; private set; }

    /// <summary>What it was paid.</summary>
    public decimal? PaidAmount { get; private set; }

    private LeaveEncashment() { }

    /// <summary>Whether HR still has to decide it.</summary>
    public bool IsPending => Status == LeaveEncashmentStatus.Pending;

    /// <summary>Asks to encash days.</summary>
    public static LeaveEncashment Ask(int companyId, int employeeId, int leaveTypeId, int year, decimal days, string? reason, DateTimeOffset now) => new()
    {
        CompanyId = companyId,
        EmployeeId = employeeId,
        LeaveTypeId = leaveTypeId,
        Year = year,
        Days = days,
        Reason = Clean(reason),
        Status = LeaveEncashmentStatus.Pending,
        RequestedAt = now,
        IsActive = true
    };

    /// <summary>HR approves it.</summary>
    public void Approve(string by, string? note, DateTimeOffset now) => Decide(LeaveEncashmentStatus.Approved, by, note, now);

    /// <summary>HR rejects it.</summary>
    public void Reject(string by, string? note, DateTimeOffset now) => Decide(LeaveEncashmentStatus.Rejected, by, note, now);

    /// <summary>The employee withdraws it.</summary>
    public void Cancel(string by, DateTimeOffset now) => Decide(LeaveEncashmentStatus.Cancelled, by, null, now);

    /// <summary>Paid by a payroll run.</summary>
    public void MarkAsPaid(int payrollRunId, decimal amount)
    {
        PayrollRunId = payrollRunId;
        PaidAmount = amount;
    }

    /// <summary>The run that paid it was cancelled; it is payable again.</summary>
    public void UndoPayment()
    {
        PayrollRunId = null;
        PaidAmount = null;
    }

    private void Decide(LeaveEncashmentStatus status, string by, string? note, DateTimeOffset now)
    {
        if (!IsPending)
            throw new DomainException(LeaveEncashmentMessages.NotWaiting);
        Status = status;
        DecidedByName = by;
        DecisionNote = Clean(note);
        DecidedAt = now;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
