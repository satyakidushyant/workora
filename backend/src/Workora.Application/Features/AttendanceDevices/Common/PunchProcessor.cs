using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.AttendanceDevices.Common;

/// <summary>Turns received punches into attendance days (FR-17.2, FR-17.3).</summary>
public interface IPunchProcessor
{
    /// <summary>
    /// Keeps each new punch, then rebuilds the day of every employee it applies to: the earliest punch (or an earlier web check-in) is
    /// check-in, the latest is check-out, and late and early-exit minutes come from the shift. Saves the changes.
    /// </summary>
    Task<PunchBatchResultDto> ProcessAsync(int companyId, int? deviceId, PunchSource source, IReadOnlyList<DevicePunchDto> punches,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IPunchProcessor"/>
public class PunchProcessor : IPunchProcessor
{
    private readonly IAttendanceDeviceRepository _devices;
    private readonly IAttendanceRepository _attendance;
    private readonly IShiftRepository _shifts;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;
    private readonly Dictionary<(int EmployeeId, DateOnly Day), Shift?> _shiftCache = new();

    public PunchProcessor(IAttendanceDeviceRepository devices, IAttendanceRepository attendance, IShiftRepository shifts, IUnitOfWork unitOfWork,
        IDateTimeProvider clock)
    {
        _devices = devices;
        _attendance = attendance;
        _shifts = shifts;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<PunchBatchResultDto> ProcessAsync(int companyId, int? deviceId, PunchSource source, IReadOnlyList<DevicePunchDto> punches,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var sent = punches.Select(p => (Code: p.EmployeeCode.Trim(), At: WholeSeconds(p.PunchedAt))).ToList();
        var distinct = sent.Distinct().ToList();
        var duplicates = sent.Count - distinct.Count;
        if (distinct.Count == 0)
        {
            return new PunchBatchResultDto(sent.Count, 0, duplicates, 0, 0, 0, 0);
        }

        var codes = distinct.Select(p => p.Code).Distinct(StringComparer.Ordinal).ToList();
        var employees = await _devices.EmployeesByCodeAsync(companyId, codes, cancellationToken);
        var existing = await _devices.ExistingPunchesAsync(companyId, codes, distinct.Min(p => p.At), distinct.Max(p => p.At), cancellationToken);
        var oldest = now.AddDays(-AttendanceDeviceLimits.MaxPunchAgeDays);
        var newest = now.AddMinutes(AttendanceDeviceLimits.MaxPunchAheadMinutes);

        var rows = new List<AttendancePunch>();
        var days = new Dictionary<(int EmployeeId, DateOnly Day), (Employee Employee, List<DateTimeOffset> Times)>();
        int unknown = 0, notEmployed = 0, outOfRange = 0;
        foreach (var (code, at) in distinct)
        {
            if (existing.Contains((code, at)))
            {
                duplicates++;
                continue;
            }

            employees.TryGetValue(code, out var employee);
            PunchOutcome outcome;
            DateOnly? day = null;
            if (at < oldest || at > newest)
            {
                outcome = PunchOutcome.OutOfRange;
                outOfRange++;
            }
            else if (employee == null)
            {
                outcome = PunchOutcome.UnknownEmployee;
                unknown++;
            }
            else
            {
                day = await DayOfAsync(employee, at, cancellationToken);
                if (day < employee.HireDate || (employee.TerminationDate is { } left && day > left))
                {
                    outcome = PunchOutcome.NotEmployed;
                    notEmployed++;
                    day = null;
                }
                else
                {
                    outcome = PunchOutcome.Applied;
                    var key = (employee.Id, day.Value);
                    if (!days.TryGetValue(key, out var entry))
                    {
                        entry = (employee, new List<DateTimeOffset>());
                        days[key] = entry;
                    }

                    entry.Times.Add(at);
                }
            }

            rows.Add(AttendancePunch.Create(companyId, deviceId, employee?.Id, code, at, now, source, outcome, day));
        }

        foreach (var ((employeeId, day), (employee, times)) in days)
        {
            times.AddRange(await _devices.AppliedPunchTimesAsync(employeeId, day, cancellationToken));
            await ApplyDayAsync(employee, day, times, cancellationToken);
        }

        await _devices.AddPunchesAsync(rows, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var applied = rows.Count(r => r.Outcome == PunchOutcome.Applied);
        return new PunchBatchResultDto(sent.Count, applied, duplicates, unknown, notEmployed, outOfRange, days.Count);
    }

    /// <summary>
    /// The attendance day of a punch on the branch's clock. Early-morning punches after a night shift that began the day before
    /// belong to that day.
    /// </summary>
    private async Task<DateOnly> DayOfAsync(Employee employee, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var (date, time) = AttendanceClock.Local(at, employee.Branch?.Timezone);
        var previous = await ShiftOnAsync(employee.Id, date.AddDays(-1), cancellationToken);
        if (previous is { SpansMidnight: true } &&
            time.ToTimeSpan() < previous.EndTime.ToTimeSpan() + TimeSpan.FromHours(AttendanceDeviceLimits.NightShiftCarryHours))
        {
            return date.AddDays(-1);
        }

        return date;
    }

    private async Task<Shift?> ShiftOnAsync(int employeeId, DateOnly day, CancellationToken cancellationToken)
    {
        if (!_shiftCache.TryGetValue((employeeId, day), out var shift))
        {
            shift = (await _shifts.GetActiveAssignmentAsync(employeeId, day, cancellationToken))?.Shift;
            _shiftCache[(employeeId, day)] = shift;
        }

        return shift;
    }

    private async Task ApplyDayAsync(Employee employee, DateOnly day, List<DateTimeOffset> times, CancellationToken cancellationToken)
    {
        var record = await _attendance.GetByDateAsync(employee.Id, day, cancellationToken);
        var assigned = await ShiftOnAsync(employee.Id, day, cancellationToken);
        var shift = record?.Shift ?? assigned;
        var timezone = employee.Branch?.Timezone;

        var first = times.Min();
        var last = times.Max();
        var checkIn = record?.CheckInTime is { } webIn && webIn < first ? webIn : first;
        var latest = record?.CheckOutTime is { } webOut && webOut > last ? webOut : last;
        DateTimeOffset? checkOut = latest - checkIn >= TimeSpan.FromMinutes(AttendanceDeviceLimits.MinCheckOutGapMinutes) ? latest : null;

        // Punches set the status only on a working day; leave, holidays and week-offs keep theirs.
        var decides = record == null || record.Status is AttendanceStatus.Present or AttendanceStatus.Late or AttendanceStatus.Absent
            or AttendanceStatus.HalfDay;
        var (late, early) = ShiftTiming.For(day, checkIn, checkOut, shift, timezone);
        var status = decides ? (late > 0 ? AttendanceStatus.Late : AttendanceStatus.Present) : record!.Status;

        if (record == null)
        {
            record = AttendanceRecord.Create(employee.Id, day, null, null, status, shiftId: assigned?.Id);
            await _attendance.AddAsync(record, cancellationToken);
        }
        else
        {
            _attendance.Update(record);
        }

        record.ApplyCorrection(checkIn, checkOut, status, shift?.ExpectedWorkHours ?? 8.0m, PunchMethod.Device);
        if (decides)
        {
            record.ApplyDayThresholds(shift);
        }

        record.SetTiming(late, early);
    }

    private static DateTimeOffset WholeSeconds(DateTimeOffset moment)
    {
        var utc = moment.ToUniversalTime();
        return new DateTimeOffset(utc.Ticks - utc.Ticks % TimeSpan.TicksPerSecond, TimeSpan.Zero);
    }
}
