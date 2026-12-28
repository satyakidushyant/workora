using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.ShiftRosters.Commands;
using Workora.Application.Features.ShiftRosters.DTOs;
using Workora.Application.Features.Shifts.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.ShiftRosters.Handlers;

/// <summary>
/// Creating, changing and deleting the active company's rotating rosters, and putting employees on them or taking them off.
/// A roster works by writing shift assignments (<see cref="IRosterFiller"/>), so check-in, attendance and swaps need no change.
/// </summary>
public class ShiftRosterCommandHandlers :
    IRequestHandler<CreateShiftRosterCommand, ApiResponse<ShiftRosterDto>>,
    IRequestHandler<UpdateShiftRosterCommand, ApiResponse<ShiftRosterDto>>,
    IRequestHandler<DeleteShiftRosterCommand, ApiResponse<bool>>,
    IRequestHandler<AssignShiftRosterCommand, ApiResponse<RosterAssignResultDto>>,
    IRequestHandler<EndEmployeeRosterCommand, ApiResponse<RosterEmployeeDto>>
{
    private readonly IShiftRosterRepository _rosters;
    private readonly IShiftRepository _shifts;
    private readonly IRosterFiller _filler;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftRosterCommandHandlers"/> class.
    /// </summary>
    public ShiftRosterCommandHandlers(IShiftRosterRepository rosters, IShiftRepository shifts, IRosterFiller filler, ITenantContext tenant,
        IDateTimeProvider clock, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _rosters = rosters;
        _shifts = shifts;
        _filler = filler;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private static ApiResponse<T> FieldFail<T>(string field, string message) => ApiResponse<T>.Fail(message, [new FieldError(field, message)]);

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftRosterDto>> Handle(CreateShiftRosterCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<ShiftRosterDto>.Fail(ShiftRosterMessages.ChooseCompany);
        if (await _rosters.NameTakenAsync(companyId, request.Name, null, cancellationToken))
        {
            return FieldFail<ShiftRosterDto>(nameof(request.Name), ShiftRosterMessages.NameTaken);
        }

        var (days, available) = await DaysAsync(companyId, request.Days, cancellationToken);
        if (!available)
        {
            return FieldFail<ShiftRosterDto>(nameof(request.Days), ShiftRosterMessages.ShiftNotAvailable);
        }

        var roster = ShiftRoster.Create(companyId, request.Name, request.Description, days);
        await _rosters.AddAsync(roster, cancellationToken);
        return await SavedAsync(roster, companyId, ShiftRosterMessages.Created, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftRosterDto>> Handle(UpdateShiftRosterCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<ShiftRosterDto>.Fail(ShiftRosterMessages.ChooseCompany);
        var roster = await _rosters.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (roster == null) return ApiResponse<ShiftRosterDto>.Fail(ShiftRosterMessages.NotFound);
        if (await _rosters.NameTakenAsync(companyId, request.Name, roster.Id, cancellationToken))
        {
            return FieldFail<ShiftRosterDto>(nameof(request.Name), ShiftRosterMessages.NameTaken);
        }

        var (days, available) = await DaysAsync(companyId, request.Days, cancellationToken);
        if (!roster.HasDays(days))
        {
            // Past days off are read from these days, so once anyone has worked the roster they stay as they are.
            if (await _rosters.EverUsedAsync(roster.Id, cancellationToken))
            {
                return FieldFail<ShiftRosterDto>(nameof(request.Days), ShiftRosterMessages.DaysInUse);
            }

            if (!available)
            {
                return FieldFail<ShiftRosterDto>(nameof(request.Days), ShiftRosterMessages.ShiftNotAvailable);
            }

            roster.SetDays(days);
        }

        roster.Update(request.Name, request.Description);
        return await SavedAsync(roster, companyId, ShiftRosterMessages.Updated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteShiftRosterCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<bool>.Fail(ShiftRosterMessages.ChooseCompany);
        var roster = await _rosters.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (roster == null) return ApiResponse<bool>.Fail(ShiftRosterMessages.NotFound);
        if (await _rosters.EverUsedAsync(roster.Id, cancellationToken)) return ApiResponse<bool>.Fail(ShiftRosterMessages.InUseCannotDelete);

        roster.Delete(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ShiftRosterMessages.Deleted);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<RosterAssignResultDto>> Handle(AssignShiftRosterCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<RosterAssignResultDto>.Fail(ShiftRosterMessages.ChooseCompany);
        var roster = await _rosters.GetForUpdateAsync(request.Uuid, companyId, cancellationToken);
        if (roster == null) return ApiResponse<RosterAssignResultDto>.Fail(ShiftRosterMessages.NotFound);

        var today = Today;
        if (request.StartDate < today.AddDays(-RosterLimits.MaxPastStartDays))
        {
            return FieldFail<RosterAssignResultDto>(nameof(request.StartDate),
                string.Format(ShiftRosterMessages.StartDateTooEarlyFormat, RosterLimits.MaxPastStartDays));
        }

        if (request.StartDate > today.AddYears(RosterLimits.MaxYearsAhead))
        {
            return FieldFail<RosterAssignResultDto>(nameof(request.StartDate),
                string.Format(ShiftRosterMessages.StartDateTooLateFormat, RosterLimits.MaxYearsAhead));
        }

        if (request.StartDay < 1 || request.StartDay > roster.CycleDays)
        {
            return FieldFail<RosterAssignResultDto>(nameof(request.StartDay),
                string.Format(ShiftRosterMessages.StartDayOutOfRangeFormat, roster.CycleDays));
        }

        var ids = await _ids.IdsOrNoMatchAsync<Employee>(request.EmployeeIds, cancellationToken);
        var employees = await _rosters.GetEmployeesAsync(companyId, ids, cancellationToken);
        if (employees.Count != ids.Count)
        {
            return FieldFail<RosterAssignResultDto>(nameof(request.EmployeeIds), ShiftRosterMessages.EmployeeNotFound);
        }

        var companyShifts = (await _shifts.GetByCompanyIdAsync(companyId, cancellationToken)).Where(s => s.IsActive).ToDictionary(s => s.Id);
        var working = new List<Shift>();
        foreach (var shiftId in roster.ShiftIds.OfType<int>().Distinct())
        {
            if (!companyShifts.TryGetValue(shiftId, out var shift)) return ApiResponse<RosterAssignResultDto>.Fail(ShiftRosterMessages.ShiftNotAvailable);
            working.Add(shift);
        }

        // All or nothing: every employee must be able to take every shift of the roster before anything changes.
        foreach (var employee in employees.OrderBy(e => ids.IndexOf(e.Id)))
        {
            foreach (var shift in working)
            {
                var problem = ShiftPlacement.CheckEligible(employee, shift, request.StartDate);
                if (problem != null) return FieldFail<RosterAssignResultDto>(nameof(request.EmployeeIds), problem);
            }
        }

        var filledUntil = request.StartDate.AddDays(-1);
        foreach (var employee in employees)
        {
            var employeeRoster = EmployeeRoster.Create(companyId, employee.Id, roster.Id, request.StartDate, request.StartDay - 1);
            await _rosters.AddEmployeeRosterAsync(employeeRoster, cancellationToken);
            await _filler.StartAsync(employeeRoster, roster, cancellationToken);
            filledUntil = employeeRoster.FilledUntil;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<RosterAssignResultDto>.Success(new RosterAssignResultDto(employees.Count, filledUntil), ShiftRosterMessages.Assigned);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<RosterEmployeeDto>> Handle(EndEmployeeRosterCommand request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<RosterEmployeeDto>.Fail(ShiftRosterMessages.ChooseCompany);
        var employeeRoster = await _rosters.GetEmployeeRosterAsync(await _ids.IdOrNoMatchAsync<EmployeeRoster>(request.Id, cancellationToken), cancellationToken);
        if (employeeRoster == null || employeeRoster.CompanyId != companyId)
        {
            return ApiResponse<RosterEmployeeDto>.Fail(ShiftRosterMessages.AssignmentNotFound);
        }

        if (!employeeRoster.IsActive) return ApiResponse<RosterEmployeeDto>.Fail(ShiftRosterMessages.AssignmentCancelled);
        var dayBefore = employeeRoster.StartDate.AddDays(-1);
        if (request.EndDate < dayBefore)
        {
            return FieldFail<RosterEmployeeDto>(nameof(request.EndDate), string.Format(ShiftRosterMessages.EndBeforeStartFormat, dayBefore));
        }

        await _filler.EndAsync(employeeRoster, request.EndDate, cancellationToken);
        // A later end than before picks the filling up again from where it stopped.
        await _filler.FillAsync(employeeRoster, employeeRoster.ShiftRoster, _filler.Horizon(), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<RosterEmployeeDto>.Success(RosterEmployeeDto.From(employeeRoster), ShiftRosterMessages.AssignmentEnded);
    }

    // The shift id of each day, looked up by uuid among the company's shifts (an unknown uuid becomes NoMatch, so it never equals a
    // saved day), and whether every shift named is an active shift of the company.
    private async Task<(List<int?> Days, bool Available)> DaysAsync(int companyId, IReadOnlyCollection<Guid?> days, CancellationToken cancellationToken)
    {
        var byUuid = (await _shifts.GetByCompanyIdAsync(companyId, cancellationToken)).ToDictionary(s => s.Uuid);
        var ids = days.Select(d => d is Guid uuid ? byUuid.TryGetValue(uuid, out var shift) ? shift.Id : EntityIdResolverExtensions.NoMatch : (int?)null).ToList();
        return (ids, days.OfType<Guid>().All(uuid => byUuid.TryGetValue(uuid, out var shift) && shift.IsActive));
    }

    private async Task<ApiResponse<ShiftRosterDto>> SavedAsync(ShiftRoster roster, int companyId, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _rosters.GetAsync(roster.Uuid, companyId, cancellationToken) ?? roster;
        var people = await _rosters.CountPeopleAsync(companyId, Today, cancellationToken);
        return ApiResponse<ShiftRosterDto>.Success(ShiftRosterDto.From(saved, people.GetValueOrDefault(saved.Id)), message);
    }
}
