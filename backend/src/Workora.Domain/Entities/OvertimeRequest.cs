using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// Extra hours an employee works (or will work) on a day, approved by their manager or HR and paid through payroll.
/// </summary>
public class OvertimeRequest : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Row version (PostgreSQL <c>xmin</c>); payroll cannot settle it while someone else changes it (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>The company the employee belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The employee.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Navigation to the employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>The day the overtime starts.</summary>
    public DateOnly OvertimeDate { get; private set; }

    /// <summary>Start time.</summary>
    public TimeOnly StartTime { get; private set; }

    /// <summary>End time; earlier than the start means the next day.</summary>
    public TimeOnly EndTime { get; private set; }

    /// <summary>Hours between start and end.</summary>
    public decimal HoursRequested { get; private set; }

    /// <summary>What the overtime was for.</summary>
    public string Reason { get; private set; } = null!;

    /// <summary>Pending, approved, rejected or cancelled.</summary>
    public OvertimeRequestStatus Status { get; private set; } = OvertimeRequestStatus.PendingManagerApproval;

    /// <summary>Who approved or rejected it.</summary>
    public int? ReviewedByUserId { get; private set; }

    /// <summary>When it was approved or rejected.</summary>
    public DateTimeOffset? ReviewedAt { get; private set; }

    /// <summary>The reviewer's comment (the reason when rejected).</summary>
    public string? ReviewComments { get; private set; }

    /// <summary>The payroll run that paid it.</summary>
    public int? PayrollRunId { get; private set; }

    /// <summary>The amount paid for it.</summary>
    public decimal? PaidAmount { get; private set; }

    private OvertimeRequest() { }

    /// <summary>Hours from start to end; an end at or before the start is on the next day.</summary>
    public static decimal HoursBetween(TimeOnly start, TimeOnly end)
    {
        var minutes = (end.ToTimeSpan() - start.ToTimeSpan()).TotalMinutes;
        if (minutes <= 0)
        {
            minutes += 24 * 60;
        }

        return Math.Round((decimal)minutes / 60m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Creates a pending request.</summary>
    public static OvertimeRequest Create(int companyId, int employeeId, DateOnly overtimeDate, TimeOnly startTime, TimeOnly endTime, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException(OvertimeMessages.OvertimeReasonIsRequired);

        return new OvertimeRequest
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            OvertimeDate = overtimeDate,
            StartTime = startTime,
            EndTime = endTime,
            HoursRequested = HoursBetween(startTime, endTime),
            Reason = reason.Trim(),
            Status = OvertimeRequestStatus.PendingManagerApproval,
            IsActive = true
        };
    }

    /// <summary>True while waiting for a decision.</summary>
    public bool IsPending => Status is OvertimeRequestStatus.PendingManagerApproval or OvertimeRequestStatus.PendingHrApproval;

    /// <summary>Approves a pending request.</summary>
    public void Approve(int reviewerUserId, string? comments)
    {
        if (!IsPending)
            throw new DomainException(OvertimeMessages.OnlyPendingOvertimeCanBeApproved);

        Status = OvertimeRequestStatus.Approved;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = DateTimeOffset.UtcNow;
        ReviewComments = string.IsNullOrWhiteSpace(comments) ? null : comments.Trim();
    }

    /// <summary>Rejects a pending request with a reason.</summary>
    public void Reject(int reviewerUserId, string reason)
    {
        if (!IsPending)
            throw new DomainException(OvertimeMessages.OnlyPendingOvertimeCanBeRejected);

        Status = OvertimeRequestStatus.Rejected;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = DateTimeOffset.UtcNow;
        ReviewComments = reason.Trim();
    }

    /// <summary>The employee withdraws a pending request.</summary>
    public void Cancel()
    {
        if (!IsPending)
            throw new DomainException(OvertimeMessages.OnlyPendingOvertimeCanBeCancelled);

        Status = OvertimeRequestStatus.Cancelled;
    }

    /// <summary>Records the payroll run that paid it.</summary>
    public void MarkAsPaid(int payrollRunId, decimal amount)
    {
        PayrollRunId = payrollRunId;
        PaidAmount = amount;
    }

    /// <summary>Makes it payable again (its payroll was cancelled).</summary>
    public void UndoPayment()
    {
        PayrollRunId = null;
        PaidAmount = null;
    }
}
