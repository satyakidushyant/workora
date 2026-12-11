using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Shifts.Common;

/// <inheritdoc />
public sealed class RosterFiller : IRosterFiller
{
    private readonly IShiftRepository _shifts;
    private readonly IShiftRosterRepository _rosters;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="RosterFiller"/> class.
    /// </summary>
    public RosterFiller(IShiftRepository shifts, IShiftRosterRepository rosters, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _shifts = shifts;
        _rosters = rosters;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public DateOnly Today() => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    /// <inheritdoc />
    public DateOnly Horizon() => Today().AddDays(RosterLimits.FillAheadDays);

    /// <inheritdoc />
    public async Task StartAsync(EmployeeRoster employeeRoster, ShiftRoster shiftRoster, CancellationToken cancellationToken)
    {
        var start = employeeRoster.StartDate;
        foreach (var assignment in await _shifts.GetOpenAssignmentsAsync(employeeRoster.EmployeeId, start, cancellationToken))
        {
            if (assignment.EffectiveFrom >= start)
            {
                assignment.Cancel();
            }
            else
            {
                assignment.EndAssignment(start.AddDays(-1));
            }
        }

        foreach (var other in await _rosters.GetRunningFromAsync(employeeRoster.EmployeeId, start, cancellationToken))
        {
            if (!ReferenceEquals(other, employeeRoster))
            {
                other.End(start.AddDays(-1));
            }
        }

        await FillAsync(employeeRoster, shiftRoster, Horizon(), cancellationToken);
    }

    /// <inheritdoc />
    public async Task FillAsync(EmployeeRoster employeeRoster, ShiftRoster shiftRoster, DateOnly until, CancellationToken cancellationToken)
    {
        var from = employeeRoster.FilledUntil.AddDays(1);
        if (from < employeeRoster.StartDate) from = employeeRoster.StartDate;
        var to = employeeRoster.EndDate is DateOnly end && end < until ? end : until;
        if (!employeeRoster.IsActive || to < from)
        {
            return;
        }

        foreach (var run in RosterCycle.Runs(shiftRoster.ShiftIds, employeeRoster.StartDate, employeeRoster.StartDayIndex, from, to))
        {
            await _shifts.AssignShiftAsync(EmployeeShiftAssignment.Create(employeeRoster.EmployeeId, run.ShiftId, run.From, run.To), cancellationToken);
        }

        employeeRoster.MarkFilled(to);
    }

    /// <inheritdoc />
    public Task EndAsync(EmployeeRoster employeeRoster, DateOnly endDate, CancellationToken cancellationToken) =>
        ShiftPlacement.EndRosterAsync(_shifts, employeeRoster, endDate, cancellationToken);

    /// <inheritdoc />
    public async Task<int> ExtendDueAsync(CancellationToken cancellationToken)
    {
        var horizon = Horizon();
        var due = await _rosters.GetDueForFillAsync(Today(), horizon, cancellationToken);
        foreach (var employeeRoster in due)
        {
            await FillAsync(employeeRoster, employeeRoster.ShiftRoster, horizon, cancellationToken);
        }

        if (due.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return due.Count;
    }
}
