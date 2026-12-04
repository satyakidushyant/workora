using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// An employee leaving: a resignation HR accepts, or an exit HR starts (a resignation recorded for the employee, or a termination).
/// The clearance steps must be done and every asset returned before HR completes it, which ends the employment on the last working day.
/// </summary>
public class EmployeeExit : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The usual clearance, in order.</summary>
    public static readonly IReadOnlyList<(ExitClearanceArea Area, string Title)> DefaultSteps =
    [
        (ExitClearanceArea.Manager, "Work handed over"),
        (ExitClearanceArea.It, "Sign-in and system access removed"),
        (ExitClearanceArea.Finance, "Final settlement worked out"),
        (ExitClearanceArea.Hr, "Exit interview held"),
        (ExitClearanceArea.Hr, "Relieving and experience letters issued"),
    ];

    private readonly List<EmployeeExitItem> _items = new();

    /// <summary>Gets the company of the employee.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the employee who leaves.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Gets the employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Gets why the employee leaves.</summary>
    public ExitType Type { get; private set; }

    /// <summary>Gets where the exit is.</summary>
    public ExitStatus Status { get; private set; }

    /// <summary>Gets the last working day the employee asked for (or HR set when starting it).</summary>
    public DateOnly RequestedLastDay { get; private set; }

    /// <summary>Gets the agreed last working day; the employment ends on it.</summary>
    public DateOnly LastWorkingDay { get; private set; }

    /// <summary>Gets the reason given.</summary>
    public string Reason { get; private set; } = null!;

    /// <summary>Gets who resigned or started the exit.</summary>
    public string SubmittedByName { get; private set; } = null!;

    /// <summary>Gets when it was submitted or started.</summary>
    public DateTimeOffset SubmittedAt { get; private set; }

    /// <summary>Gets who accepted the resignation (or started the exit).</summary>
    public string? AcceptedByName { get; private set; }

    /// <summary>Gets when it was accepted.</summary>
    public DateTimeOffset? AcceptedAt { get; private set; }

    /// <summary>Gets HR's note on accepting or withdrawing it.</summary>
    public string? HrNote { get; private set; }

    /// <summary>Gets who completed or withdrew it.</summary>
    public string? ClosedByName { get; private set; }

    /// <summary>Gets when it was completed or withdrawn.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>Gets the clearance steps.</summary>
    public IReadOnlyCollection<EmployeeExitItem> Items => _items.AsReadOnly();

    /// <summary>Gets whether it is still open (submitted or in clearance).</summary>
    public bool IsOpen => Status is ExitStatus.Submitted or ExitStatus.InClearance;

    private EmployeeExit() { }

    private static EmployeeExit New(int companyId, int employeeId, ExitType type, ExitStatus status, DateOnly lastDay, string reason, string by,
        DateTimeOffset now)
    {
        var exit = new EmployeeExit
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            Type = type,
            Status = status,
            RequestedLastDay = lastDay,
            LastWorkingDay = lastDay,
            Reason = reason,
            SubmittedByName = by,
            SubmittedAt = now,
            IsActive = true
        };
        var order = 0;
        foreach (var (area, title) in DefaultSteps)
            exit._items.Add(EmployeeExitItem.Create(area, title, ++order));
        return exit;
    }

    /// <summary>The employee resigns; HR accepts it next.</summary>
    public static EmployeeExit Resign(int companyId, int employeeId, DateOnly requestedLastDay, string reason, string by, DateTimeOffset now) =>
        New(companyId, employeeId, ExitType.Resignation, ExitStatus.Submitted, requestedLastDay, reason, by, now);

    /// <summary>HR starts an exit, already accepted: a resignation recorded for the employee, or a termination.</summary>
    public static EmployeeExit Start(int companyId, int employeeId, ExitType type, DateOnly lastWorkingDay, string reason, string by, DateTimeOffset now)
    {
        var exit = New(companyId, employeeId, type, ExitStatus.InClearance, lastWorkingDay, reason, by, now);
        exit.AcceptedByName = by;
        exit.AcceptedAt = now;
        return exit;
    }

    /// <summary>HR accepts the resignation with the agreed last working day.</summary>
    public void Accept(DateOnly lastWorkingDay, string by, string? note, DateTimeOffset now)
    {
        Status = ExitStatus.InClearance;
        LastWorkingDay = lastWorkingDay;
        AcceptedByName = by;
        AcceptedAt = now;
        HrNote = note;
    }

    /// <summary>The employee (before acceptance) or HR withdraws it; the employee stays.</summary>
    public void Withdraw(string by, string? note, DateTimeOffset now)
    {
        Status = ExitStatus.Withdrawn;
        ClosedByName = by;
        ClosedAt = now;
        if (note != null) HrNote = note;
    }

    /// <summary>HR completes it once the clearance is done.</summary>
    public void Complete(string by, DateTimeOffset now)
    {
        Status = ExitStatus.Completed;
        ClosedByName = by;
        ClosedAt = now;
    }
}
