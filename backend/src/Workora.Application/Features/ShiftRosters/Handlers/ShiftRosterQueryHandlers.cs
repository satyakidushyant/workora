using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Application.Features.ShiftRosters.Queries;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Handlers;

/// <summary>
/// Reading the active company's rotating rosters, who is on them, and the monthly roster grid.
/// </summary>
public class ShiftRosterQueryHandlers :
    IRequestHandler<GetShiftRostersQuery, ApiResponse<List<ShiftRosterDto>>>,
    IRequestHandler<GetShiftRosterQuery, ApiResponse<ShiftRosterDto>>,
    IRequestHandler<GetShiftRosterEmployeesQuery, ApiResponse<List<RosterEmployeeDto>>>,
    IRequestHandler<GetRosterGridQuery, ApiResponse<RosterGridDto>>
{
    private readonly IShiftRosterRepository _rosters;
    private readonly IShiftRepository _shifts;
    private readonly IHolidayRepository _holidays;
    private readonly IEmployeeDaysOff _daysOff;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftRosterQueryHandlers"/> class.
    /// </summary>
    public ShiftRosterQueryHandlers(IShiftRosterRepository rosters, IShiftRepository shifts, IHolidayRepository holidays, IEmployeeDaysOff daysOff,
        ITenantContext tenant, IDateTimeProvider clock,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _rosters = rosters;
        _shifts = shifts;
        _holidays = holidays;
        _daysOff = daysOff;
        _tenant = tenant;
        _clock = clock;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    /// <inheritdoc />
    public async Task<ApiResponse<List<ShiftRosterDto>>> Handle(GetShiftRostersQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<List<ShiftRosterDto>>.Fail(ShiftRosterMessages.ChooseCompany);
        var rosters = await _rosters.ListAsync(companyId, cancellationToken);
        var people = await _rosters.CountPeopleAsync(companyId, Today, cancellationToken);
        return ApiResponse<List<ShiftRosterDto>>.Success(rosters.Select(r => ShiftRosterDto.From(r, people.GetValueOrDefault(r.Id))).ToList(),
            ShiftRosterMessages.Retrieved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftRosterDto>> Handle(GetShiftRosterQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<ShiftRosterDto>.Fail(ShiftRosterMessages.ChooseCompany);
        var roster = await _rosters.GetAsync(request.Uuid, companyId, cancellationToken);
        if (roster == null) return ApiResponse<ShiftRosterDto>.Fail(ShiftRosterMessages.NotFound);
        var people = await _rosters.CountPeopleAsync(companyId, Today, cancellationToken);
        return ApiResponse<ShiftRosterDto>.Success(ShiftRosterDto.From(roster, people.GetValueOrDefault(roster.Id)), ShiftRosterMessages.Retrieved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<List<RosterEmployeeDto>>> Handle(GetShiftRosterEmployeesQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<List<RosterEmployeeDto>>.Fail(ShiftRosterMessages.ChooseCompany);
        var roster = await _rosters.GetAsync(request.Uuid, companyId, cancellationToken);
        if (roster == null) return ApiResponse<List<RosterEmployeeDto>>.Fail(ShiftRosterMessages.NotFound);
        var people = await _rosters.GetPeopleAsync(roster.Id, Today, cancellationToken);
        return ApiResponse<List<RosterEmployeeDto>>.Success(people.Select(RosterEmployeeDto.From).ToList(), ShiftRosterMessages.EmployeesRetrieved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<RosterGridDto>> Handle(GetRosterGridQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<RosterGridDto>.Fail(ShiftRosterMessages.ChooseCompany);
        var first = new DateOnly(request.Year, request.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var dates = Enumerable.Range(0, last.Day).Select(first.AddDays).ToList();

        // Company-wide holidays only: a branch's own holidays differ per employee and are not shown in the shared header.
        var holidays = (await _holidays.GetHolidaysAsync(request.Year, null, companyId, cancellationToken))
            .Where(h => h.BranchId == null && h.Date >= first && h.Date <= last)
            .GroupBy(h => h.Date).ToDictionary(g => g.Key, g => g.First().Name);
        var days = dates.Select(d => new RosterGridDayDto(d, holidays.ContainsKey(d), holidays.GetValueOrDefault(d))).ToList();

        var employees = await _rosters.GetCurrentEmployeesAsync(companyId, await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken), cancellationToken);
        if (employees.Count == 0)
        {
            return ApiResponse<RosterGridDto>.Success(new RosterGridDto(request.Year, request.Month, days, []), ShiftRosterMessages.GridRetrieved);
        }

        var ids = employees.Select(e => e.Id).ToList();
        var assignments = (await _shifts.GetRosterAsync(companyId, first, last, cancellationToken))
            .GroupBy(a => a.EmployeeId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.EffectiveFrom).ThenByDescending(a => a.Id).ToList());
        var rosters = (await _rosters.GetOverlappingAsync(companyId, ids, first, last, cancellationToken)).ToLookup(r => r.EmployeeId);
        var isDayOff = await _daysOff.ForAsync(companyId, employees, first, last, cancellationToken);

        var rows = employees.Select(e =>
        {
            var own = assignments.GetValueOrDefault(e.Id) ?? [];
            var cells = dates.Select(d => Cell(d, own.FirstOrDefault(a => a.EffectiveFrom <= d && (a.EffectiveTo == null || a.EffectiveTo >= d)),
                isDayOff(e.Id, d))).ToList();
            return new RosterGridEmployeeDto(e.Id, e.Uuid, e.EmployeeCode, $"{e.FirstName} {e.LastName}".Trim(), e.Department?.Name,
                MainRoster(rosters[e.Id], first, last)?.ShiftRoster.Name, cells);
        }).ToList();

        return ApiResponse<RosterGridDto>.Success(new RosterGridDto(request.Year, request.Month, days, rows), ShiftRosterMessages.GridRetrieved);
    }

    private static RosterGridCellDto Cell(DateOnly date, EmployeeShiftAssignment? assignment, bool off)
    {
        var kind = off ? RosterLimits.CellOff : assignment != null ? RosterLimits.CellShift : RosterLimits.CellNone;
        return new RosterGridCellDto(date, kind, assignment?.Shift?.Uuid, assignment?.Shift?.Code, assignment?.Shift?.Name);
    }

    // The roster covering most days of the month; on a tie the one that started last.
    private static EmployeeRoster? MainRoster(IEnumerable<EmployeeRoster> rosters, DateOnly first, DateOnly last) =>
        rosters
            .Select(r =>
            {
                var from = r.StartDate > first ? r.StartDate : first;
                var to = r.EndDate is DateOnly end && end < last ? end : last;
                return (Roster: r, Days: to.DayNumber - from.DayNumber + 1);
            })
            .Where(x => x.Days > 0)
            .OrderByDescending(x => x.Days).ThenByDescending(x => x.Roster.StartDate)
            .Select(x => x.Roster)
            .FirstOrDefault();
}
