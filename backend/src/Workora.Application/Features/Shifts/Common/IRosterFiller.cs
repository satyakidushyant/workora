using Workora.Domain.Entities;

namespace Workora.Application.Features.Shifts.Common;

/// <summary>
/// Writes a rotating roster out as shift assignments, which check-in, attendance and swaps already read. A roster is filled up to
/// <c>RosterLimits.FillAheadDays</c> after today (India time); a daily job keeps it that far ahead.
/// </summary>
public interface IRosterFiller
{
    /// <summary>Today in India time.</summary>
    DateOnly Today();

    /// <summary>The last day rosters are filled to: <c>RosterLimits.FillAheadDays</c> after today.</summary>
    DateOnly Horizon();

    /// <summary>
    /// Starts a new roster assignment: the employee's shift assignments from its start date are ended the day before (or cancelled
    /// when they start on or after it), any other running roster of the employee ends the day before, and the roster is filled to the
    /// horizon. Call <c>SaveChangesAsync</c> afterwards.
    /// </summary>
    Task StartAsync(EmployeeRoster employeeRoster, ShiftRoster shiftRoster, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the shift assignments from the day after the last filled one (the start date at the earliest) to
    /// <paramref name="until"/> (the end date at the latest). Call <c>SaveChangesAsync</c> afterwards.
    /// </summary>
    Task FillAsync(EmployeeRoster employeeRoster, ShiftRoster shiftRoster, DateOnly until, CancellationToken cancellationToken);

    /// <summary>
    /// Ends the roster assignment after <paramref name="endDate"/> and cancels or shortens the assignments it wrote out after that day.
    /// Call <c>SaveChangesAsync</c> afterwards.
    /// </summary>
    Task EndAsync(EmployeeRoster employeeRoster, DateOnly endDate, CancellationToken cancellationToken);

    /// <summary>
    /// Extends every active roster assignment of the tenant in context that is filled short of the horizon and has not ended, and saves.
    /// </summary>
    /// <returns>How many roster assignments were extended.</returns>
    Task<int> ExtendDueAsync(CancellationToken cancellationToken);
}
