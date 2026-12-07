using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Tracks an employee's annual allocated, used, and pending leave balances for a specific leave type.
/// </summary>
public class LeaveBalance : TenantAuditableEntity
{
    /// <summary>
    /// Foreign key identifier for the employee.
    /// </summary>
    public int EmployeeId { get; private set; }

    /// <summary>
    /// Navigation property to the employee.
    /// </summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>
    /// Foreign key identifier for the leave type.
    /// </summary>
    public int LeaveTypeId { get; private set; }

    /// <summary>
    /// Navigation property to the leave type.
    /// </summary>
    public LeaveType LeaveType { get; private set; } = null!;

    /// <summary>
    /// The calendar year of the balance (e.g. 2026).
    /// </summary>
    public int Year { get; private set; }

    /// <summary>
    /// Total days allocated for the year (including carryover).
    /// </summary>
    public decimal AllocatedDays { get; private set; }

    /// <summary>
    /// Total approved days taken.
    /// </summary>
    public decimal UsedDays { get; private set; }

    /// <summary>
    /// Days currently reserved in pending approval requests.
    /// </summary>
    public decimal PendingDays { get; private set; }

    /// <summary>
    /// The last month of the year credited (12 when the whole quota was credited at once).
    /// </summary>
    public int AccruedThroughMonth { get; private set; } = 12;

    /// <summary>
    /// Unused days brought from the previous year; null until the carry forward has been worked out.
    /// </summary>
    public decimal? CarriedForwardDays { get; private set; }

    /// <summary>Days paid out instead of taken this year; already counted in <see cref="UsedDays"/>.</summary>
    public decimal EncashedDays { get; private set; }

    /// <summary>
    /// Gets the net available days remaining.
    /// </summary>
    public decimal AvailableDays => AllocatedDays - UsedDays - PendingDays;

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private LeaveBalance() { }

    /// <summary>
    /// Creates a new LeaveBalance instance.
    /// </summary>
    public static LeaveBalance Create(
        int employeeId,
        int leaveTypeId,
        int year,
        decimal allocatedDays,
        decimal usedDays = 0,
        decimal pendingDays = 0,
        int accruedThroughMonth = 12)
    {
        return new LeaveBalance
        {
            EmployeeId = employeeId,
            LeaveTypeId = leaveTypeId,
            Year = year,
            AllocatedDays = allocatedDays,
            UsedDays = usedDays,
            PendingDays = pendingDays,
            AccruedThroughMonth = Math.Clamp(accruedThroughMonth, 0, 12),
            IsActive = true
        };
    }

    /// <summary>
    /// Reserves days when a request is submitted.
    /// </summary>
    public void ReserveDays(decimal days)
    {
        PendingDays += days;
    }

    /// <summary>
    /// Deducts days upon final approval of a leave request.
    /// </summary>
    public void ApplyApproval(decimal days)
    {
        PendingDays = Math.Max(0, PendingDays - days);
        UsedDays += days;
    }

    /// <summary>
    /// Releases reserved days when a request is rejected or cancelled.
    /// </summary>
    /// <summary>Encashment approved: the held days become used, and are counted as encashed.</summary>
    public void ApplyEncashment(decimal days)
    {
        ApplyApproval(days);
        EncashedDays += days;
    }

    public void ReleaseDays(decimal days)
    {
        PendingDays = Math.Max(0, PendingDays - days);
    }

    /// <summary>
    /// Gives back days of an approved leave that was cancelled.
    /// </summary>
    public void RefundUsedDays(decimal days)
    {
        UsedDays = Math.Max(0, UsedDays - days);
    }

    /// <summary>
    /// Sets the number of days granted for the year.
    /// </summary>
    public void SetAllocation(decimal allocatedDays)
    {
        AllocatedDays = allocatedDays;
    }

    /// <summary>
    /// Credits days accrued up to the given month.
    /// </summary>
    /// <param name="days">Days credited.</param>
    /// <param name="throughMonth">The last month now credited.</param>
    public void Accrue(decimal days, int throughMonth)
    {
        AllocatedDays += days;
        AccruedThroughMonth = Math.Clamp(throughMonth, 0, 12);
    }

    /// <summary>
    /// Adds the days carried from the previous year (once).
    /// </summary>
    /// <param name="days">Days carried forward; 0 records that none were.</param>
    public void CarryForward(decimal days)
    {
        CarriedForwardDays = days;
        AllocatedDays += days;
    }
}
