using Workora.Domain.Common;

using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a work schedule shift window.
/// </summary>
public class Shift : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// Foreign key identifier for the parent company.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>
    /// Optional branch ID for location-specific shifts.
    /// </summary>
    public int? BranchId { get; private set; }

    /// <summary>
    /// Name of the shift (e.g., "General Day Shift", "Night Shift").
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Unique code for the shift.
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Scheduled start time of the shift.
    /// </summary>
    public TimeOnly StartTime { get; private set; }

    /// <summary>
    /// Scheduled end time of the shift.
    /// </summary>
    public TimeOnly EndTime { get; private set; }

    /// <summary>
    /// Indicates whether the shift spans across midnight into the next day.
    /// </summary>
    public bool SpansMidnight { get; private set; }

    /// <summary>
    /// Grace period in minutes allowed after start time before late marking.
    /// </summary>
    public int GracePeriodMinutes { get; private set; } = 15;

    /// <summary>
    /// Scheduled total break time in minutes.
    /// </summary>
    public int BreakMinutes { get; private set; } = 60;

    /// <summary>
    /// Hours between check-in and check-out below which the day counts as absent; null when not applied.
    /// </summary>
    public decimal? HalfDayHours { get; private set; }

    /// <summary>
    /// Hours between check-in and check-out below which the day counts as a half day; null when not applied.
    /// </summary>
    public decimal? FullDayHours { get; private set; }

    /// <summary>
    /// Brief description of the shift.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Shift() { }

    /// <summary>
    /// Creates a new Shift instance.
    /// </summary>
    public static Shift Create(
        int companyId,
        string name,
        string code,
        TimeOnly startTime,
        TimeOnly endTime,
        bool spansMidnight = false,
        int gracePeriodMinutes = 15,
        int breakMinutes = 60,
        int? branchId = null,
        string? description = null,
        decimal? halfDayHours = null,
        decimal? fullDayHours = null)
    {
        return new Shift
        {
            HalfDayHours = halfDayHours,
            FullDayHours = fullDayHours,
            CompanyId = companyId,
            Name = name,
            Code = code.ToUpperInvariant(),
            StartTime = startTime,
            EndTime = endTime,
            SpansMidnight = spansMidnight,
            GracePeriodMinutes = gracePeriodMinutes,
            BreakMinutes = breakMinutes,
            BranchId = branchId,
            Description = description,
            IsActive = true
        };
    }

    /// <summary>
    /// Length of a shift in minutes from start to end, crossing midnight when <paramref name="spansMidnight"/> is set.
    /// </summary>
    public static int DurationMinutes(TimeOnly startTime, TimeOnly endTime, bool spansMidnight)
    {
        var minutes = (int)(endTime.ToTimeSpan() - startTime.ToTimeSpan()).TotalMinutes;
        return spansMidnight && minutes <= 0 ? minutes + 24 * 60 : minutes;
    }

    /// <summary>
    /// Hours an employee is expected to work in this shift (length minus break); overtime starts after this.
    /// </summary>
    public decimal ExpectedWorkHours => Math.Max(0, DurationMinutes(StartTime, EndTime, SpansMidnight) - BreakMinutes) / 60m;

    /// <summary>
    /// How a worked day of <paramref name="workedHours"/> counts under this shift's thresholds: absent below the half-day
    /// hours, a half day below the full-day hours, otherwise null (the day stands as checked in).
    /// </summary>
    public AttendanceStatus? ShortDayStatus(decimal workedHours)
    {
        if (HalfDayHours is decimal half && workedHours < half)
        {
            return AttendanceStatus.Absent;
        }

        if (FullDayHours is decimal full && workedHours < full)
        {
            return AttendanceStatus.HalfDay;
        }

        return null;
    }

    /// <summary>
    /// Updates shift details.
    /// </summary>
    public void Update(
        string name,
        string code,
        TimeOnly startTime,
        TimeOnly endTime,
        bool spansMidnight,
        int gracePeriodMinutes,
        int breakMinutes,
        int? branchId,
        string? description,
        decimal? halfDayHours = null,
        decimal? fullDayHours = null)
    {
        HalfDayHours = halfDayHours;
        FullDayHours = fullDayHours;
        Name = name;
        Code = code.ToUpperInvariant();
        StartTime = startTime;
        EndTime = endTime;
        SpansMidnight = spansMidnight;
        GracePeriodMinutes = gracePeriodMinutes;
        BreakMinutes = breakMinutes;
        BranchId = branchId;
        Description = description;
    }
}
