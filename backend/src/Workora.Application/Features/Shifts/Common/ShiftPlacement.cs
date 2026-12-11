using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Shifts.Common;

/// <summary>
/// Rules shared by single, bulk and swap shift assignment.
/// </summary>
public static class ShiftPlacement
{
    /// <summary>
    /// Returns why the employee cannot be given the shift from <paramref name="from"/>, or <c>null</c> when allowed.
    /// </summary>
    public static string? CheckEligible(Employee employee, Shift shift, DateOnly from)
    {
        var name = $"{employee.FirstName} {employee.LastName}".Trim();
        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
        {
            return string.Format(ShiftMessages.HasLeftCompanyFormat, name);
        }

        if (employee.CompanyId != shift.CompanyId)
        {
            return string.Format(ShiftMessages.WorksForAnotherCompanyThanThisFormat, name);
        }

        if (from < employee.HireDate)
        {
            return string.Format(ShiftMessages.JoinsOnStartShiftOnOrFormat, name, employee.HireDate);
        }

        return null;
    }

    /// <summary>
    /// Puts the employee on a shift for one day only: the assignment covering the day is ended the day before (or cancelled when it
    /// starts that day) and picks up again the day after, so the rest of the roster is unchanged.
    /// </summary>
    public static async Task PlaceForDayAsync(IShiftRepository repository, int employeeId, int shiftId, DateOnly day, CancellationToken cancellationToken)
    {
        var current = await repository.GetActiveAssignmentAsync(employeeId, day, cancellationToken);
        if (current != null)
        {
            var until = current.EffectiveTo;
            if (current.EffectiveFrom >= day)
            {
                current.Cancel();
            }
            else
            {
                current.EndAssignment(day.AddDays(-1));
            }

            if (until == null || until.Value > day)
            {
                await repository.AssignShiftAsync(EmployeeShiftAssignment.Create(employeeId, current.ShiftId, day.AddDays(1), until), cancellationToken);
            }
        }

        await repository.AssignShiftAsync(EmployeeShiftAssignment.Create(employeeId, shiftId, day, day), cancellationToken);
    }

    /// <summary>
    /// Gives the employee <paramref name="shiftId"/> from <paramref name="from"/>: a running assignment ends the day
    /// before, and one that would only start later is cancelled. A rotating roster running on or after <paramref name="from"/>
    /// (and starting no later than <paramref name="to"/>) ends the day before, with its later shifts. Call <c>SaveChangesAsync</c> afterwards.
    /// </summary>
    public static async Task PlaceAsync(
        IShiftRepository repository,
        IShiftRosterRepository rosters,
        int employeeId,
        int shiftId,
        DateOnly from,
        DateOnly? to,
        CancellationToken cancellationToken)
    {
        foreach (var roster in await rosters.GetRunningFromAsync(employeeId, from, cancellationToken))
        {
            if (to == null || roster.StartDate <= to.Value)
            {
                await EndRosterAsync(repository, roster, from.AddDays(-1), cancellationToken);
            }
        }

        var open = await repository.GetOpenAssignmentsAsync(employeeId, from, cancellationToken);
        foreach (var assignment in open)
        {
            // Skips later ones and those an ended roster has just cancelled.
            if ((to.HasValue && assignment.EffectiveFrom > to.Value) || !assignment.IsActive)
            {
                continue;
            }

            if (assignment.EffectiveFrom >= from)
            {
                assignment.Cancel();
            }
            else
            {
                assignment.EndAssignment(from.AddDays(-1));
            }
        }

        await repository.AssignShiftAsync(EmployeeShiftAssignment.Create(employeeId, shiftId, from, to), cancellationToken);
    }

    /// <summary>
    /// Ends a rotating roster after <paramref name="endDate"/> (the day before it starts at the earliest, which cancels it). Of the
    /// assignments the roster wrote out (starting from its start date up to the last day it filled), those starting after the end are
    /// cancelled and the one running over it ends on it. Call <c>SaveChangesAsync</c> afterwards.
    /// </summary>
    public static async Task EndRosterAsync(IShiftRepository repository, EmployeeRoster roster, DateOnly endDate, CancellationToken cancellationToken)
    {
        var filledUntil = roster.FilledUntil;
        roster.End(endDate);
        var end = roster.EndDate!.Value;
        if (filledUntil <= end)
        {
            return;
        }

        foreach (var row in await repository.GetOpenAssignmentsAsync(roster.EmployeeId, end, cancellationToken))
        {
            if (!row.IsActive || row.EffectiveFrom < roster.StartDate || row.EffectiveFrom > filledUntil)
            {
                continue;
            }

            if (row.EffectiveFrom > end)
            {
                row.Cancel();
            }
            else if (row.EffectiveTo == null || row.EffectiveTo.Value > end)
            {
                row.EndAssignment(end);
            }
        }
    }
}
