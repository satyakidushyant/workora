using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Shifts.Commands;
using Workora.Application.Features.Shifts.Common;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Application.Features.Shifts.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Handlers;

/// <summary>
/// Shift swaps between colleagues of one company (FR-20.2): an employee asks a colleague for one day, the colleague accepts or
/// declines, then HR (<c>shifts.manage</c>) approves and both employees' rosters change for that day only, or rejects.
/// </summary>
public class ShiftSwapHandlers :
    IRequestHandler<GetShiftSwapsQuery, ApiResponse<ShiftSwapListDto>>,
    IRequestHandler<GetShiftSwapOptionsQuery, ApiResponse<ShiftSwapOptionsDto>>,
    IRequestHandler<RequestShiftSwapCommand, ApiResponse<ShiftSwapDto>>,
    IRequestHandler<AnswerShiftSwapCommand, ApiResponse<ShiftSwapDto>>,
    IRequestHandler<ApproveShiftSwapCommand, ApiResponse<ShiftSwapDto>>,
    IRequestHandler<RejectShiftSwapCommand, ApiResponse<ShiftSwapDto>>,
    IRequestHandler<CancelShiftSwapCommand, ApiResponse<ShiftSwapDto>>
{
    private readonly IShiftSwapRepository _swaps;
    private readonly IShiftRepository _shifts;
    private readonly IEmployeeRepository _employees;
    private readonly IUserRepository _users;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShiftSwapHandlers"/> class.
    /// </summary>
    public ShiftSwapHandlers(IShiftSwapRepository swaps, IShiftRepository shifts, IEmployeeRepository employees, IUserRepository users,
        ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, ITenantContext tenant, IDateTimeProvider clock, INotifier notifier,
        IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _swaps = swaps;
        _shifts = shifts;
        _employees = employees;
        _users = users;
        _self = self;
        _currentUser = currentUser;
        _tenant = tenant;
        _clock = clock;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    /// <summary>The caller: their employee record (if any), their name for the record, and whether they are HR.</summary>
    private sealed record Caller(Employee? Employee, string Name, bool IsHr)
    {
        private int? EmployeeId => Employee?.Id;

        public bool IsInvolved(ShiftSwap s) => EmployeeId.HasValue && (s.RequesterId == EmployeeId || s.ColleagueId == EmployeeId);

        public bool CanSee(ShiftSwap s) => IsHr || IsInvolved(s);

        public bool CanAnswer(ShiftSwap s) => s.Status == ShiftSwapStatus.WithColleague && EmployeeId.HasValue && s.ColleagueId == EmployeeId;

        public bool CanApprove(ShiftSwap s) => IsHr && s.Status == ShiftSwapStatus.WithHr && !IsInvolved(s);

        public bool CanReject(ShiftSwap s) => IsHr && s.IsOpen && !IsInvolved(s);

        public bool CanCancel(ShiftSwap s) => s.IsOpen && EmployeeId.HasValue && s.RequesterId == EmployeeId;
    }

    private async Task<Caller> CallerAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var name = employee != null ? FullName(employee) : string.Empty;
        if (_currentUser.UserId is Guid uid)
        {
            var user = await _users.GetByUuidAsync(uid, cancellationToken);
            if (user != null) name = $"{user.FirstName} {user.LastName}".Trim();
        }
        if (name.Length > ShiftSwapLimits.NameMaxLength) name = name[..ShiftSwapLimits.NameMaxLength];
        return new Caller(employee, name, _currentUser.HasPermission(PolicyNames.Shifts.Manage));
    }

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private DateTimeOffset Now => _clock.UtcNow;

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);

    private static string FullName(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    private static string Day(DateOnly d) => d.ToString("dd MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static bool HasLeft(Employee e, DateOnly day) =>
        e.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated || (e.TerminationDate.HasValue && e.TerminationDate.Value < day);

    private static ShiftSwapDto ToDto(ShiftSwap s, Caller c) => new(
        s.Uuid, s.Requester.Uuid, FullName(s.Requester), s.Requester.EmployeeCode, s.Colleague.Uuid, FullName(s.Colleague), s.Colleague.EmployeeCode,
        s.SwapDate, ShiftSlotDto.From(s.RequesterShift), ShiftSlotDto.From(s.ColleagueShift), s.Reason, s.Status, s.RequestedAt,
        s.ColleagueAnsweredAt, s.ColleagueNote, s.DecidedByName, s.DecidedAt, s.DecisionNote,
        c.CanAnswer(s), c.CanApprove(s), c.CanReject(s), c.CanCancel(s));

    private async Task<(ShiftSwap? Swap, Caller Caller)> LoadAsync(Guid uuid, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var companyId = ActiveCompanyId() ?? caller.Employee?.CompanyId;
        var swap = companyId == null ? null : await _swaps.GetInCompanyAsync(companyId.Value, await _ids.IdOrNoMatchAsync<ShiftSwap>(uuid, cancellationToken), cancellationToken);
        return (swap != null && caller.CanSee(swap) ? swap : null, caller);
    }

    private async Task<ApiResponse<ShiftSwapDto>> SavedAsync(ShiftSwap swap, Caller caller, string message, CancellationToken cancellationToken)
    {
        _swaps.Update(swap);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ShiftSwapDto>.Success(ToDto(swap, caller), message);
    }

    #region Queries
    /// <inheritdoc />
    public async Task<ApiResponse<ShiftSwapListDto>> Handle(GetShiftSwapsQuery request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var companyId = ActiveCompanyId() ?? caller.Employee?.CompanyId;
        if (companyId == null) return ApiResponse<ShiftSwapListDto>.Fail(ShiftSwapMessages.NoCompany);
        if (!caller.IsHr && caller.Employee == null)
        {
            return ApiResponse<ShiftSwapListDto>.Success(new ShiftSwapListDto(Array.Empty<ShiftSwapDto>(), false, false, 0), ShiftSwapMessages.Listed);
        }

        var swaps = await _swaps.GetForCompanyAsync(companyId.Value, request.Status, caller.IsHr ? null : caller.Employee!.Id, cancellationToken);
        var visible = swaps.Where(caller.CanSee).ToList();
        var waiting = visible.Count(s => caller.CanAnswer(s) || caller.CanApprove(s));
        var canAsk = caller.Employee != null && caller.Employee.CompanyId == companyId;
        return ApiResponse<ShiftSwapListDto>.Success(
            new ShiftSwapListDto(visible.Select(s => ToDto(s, caller)).ToList(), caller.IsHr, canAsk, waiting), ShiftSwapMessages.Listed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftSwapOptionsDto>> Handle(GetShiftSwapOptionsQuery request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var earliest = Today.AddDays(1);
        var latest = Today.AddDays(ShiftSwapLimits.MaxDaysAhead);
        var me = caller.Employee;
        if (me == null)
        {
            return ApiResponse<ShiftSwapOptionsDto>.Success(
                new ShiftSwapOptionsDto(request.Date, earliest, latest, false, null, Array.Empty<SwapColleagueDto>()), ShiftSwapMessages.OptionsListed);
        }

        var roster = await _shifts.GetRosterAsync(me.CompanyId, request.Date, request.Date, cancellationToken);
        var onDay = roster
            .GroupBy(a => a.EmployeeId)
            .Select(g => g.OrderByDescending(a => a.EffectiveFrom).First())
            .ToList();
        var mine = onDay.FirstOrDefault(a => a.EmployeeId == me.Id);
        var busy = await _swaps.GetEmployeesWithOpenSwapAsync(me.CompanyId, request.Date, cancellationToken);
        var colleagues = mine == null || busy.Contains(me.Id)
            ? new List<SwapColleagueDto>()
            : onDay
                .Where(a => a.EmployeeId != me.Id && a.ShiftId != mine.ShiftId && !busy.Contains(a.EmployeeId) && !HasLeft(a.Employee, request.Date))
                .Select(a => new SwapColleagueDto(a.Employee.Uuid, FullName(a.Employee), a.Employee.EmployeeCode, a.Employee.Department?.Name,
                    ShiftSlotDto.From(a.Shift)))
                .OrderBy(c => c.Name)
                .ToList();
        return ApiResponse<ShiftSwapOptionsDto>.Success(
            new ShiftSwapOptionsDto(request.Date, earliest, latest, true, mine == null ? null : ShiftSlotDto.From(mine.Shift), colleagues),
            ShiftSwapMessages.OptionsListed);
    }
    #endregion

    #region Commands
    /// <inheritdoc />
    public async Task<ApiResponse<ShiftSwapDto>> Handle(RequestShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var me = caller.Employee;
        if (me == null) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NoEmployee);
        if (request.ColleagueId == me.Uuid) return FieldFail<ShiftSwapDto>("colleagueId", ShiftSwapMessages.SelfSwap);

        var colleague = await _employees.GetByUuidAsync(request.ColleagueId, cancellationToken);
        if (colleague == null || colleague.CompanyId != me.CompanyId) return FieldFail<ShiftSwapDto>("colleagueId", ShiftSwapMessages.ColleagueNotFound);
        if (HasLeft(colleague, request.SwapDate))
            return FieldFail<ShiftSwapDto>("colleagueId", string.Format(ShiftSwapMessages.ColleagueLeftFormat, FullName(colleague)));

        if (request.SwapDate <= Today) return FieldFail<ShiftSwapDto>("swapDate", ShiftSwapMessages.MustBeAhead);
        if (request.SwapDate > Today.AddDays(ShiftSwapLimits.MaxDaysAhead))
            return FieldFail<ShiftSwapDto>("swapDate", string.Format(ShiftSwapMessages.TooFarAheadFormat, ShiftSwapLimits.MaxDaysAhead));

        var mine = await _shifts.GetActiveAssignmentAsync(me.Id, request.SwapDate, cancellationToken);
        if (mine == null) return FieldFail<ShiftSwapDto>("swapDate", string.Format(ShiftSwapMessages.NoShiftForYouFormat, Day(request.SwapDate)));
        var theirs = await _shifts.GetActiveAssignmentAsync(colleague.Id, request.SwapDate, cancellationToken);
        if (theirs == null)
            return FieldFail<ShiftSwapDto>("colleagueId", string.Format(ShiftSwapMessages.ColleagueNoShiftFormat, FullName(colleague), Day(request.SwapDate)));
        if (theirs.ShiftId == mine.ShiftId)
            return FieldFail<ShiftSwapDto>("colleagueId", string.Format(ShiftSwapMessages.SameShiftFormat, FullName(colleague), Day(request.SwapDate)));

        var busy = await _swaps.GetEmployeesWithOpenSwapAsync(me.CompanyId, request.SwapDate, cancellationToken);
        if (busy.Contains(me.Id) || busy.Contains(colleague.Id))
            return FieldFail<ShiftSwapDto>("swapDate", string.Format(ShiftSwapMessages.AlreadyOpenFormat, Day(request.SwapDate)));

        var swap = ShiftSwap.Create(me.CompanyId, me.Id, colleague.Id, request.SwapDate, mine.ShiftId, theirs.ShiftId, request.Reason!.Trim(), Now);
        await _swaps.AddAsync(swap, cancellationToken);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(colleague.Id), NotificationTexts.ShiftSwapAsked(FullName(me), request.SwapDate),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _swaps.GetInCompanyAsync(me.CompanyId, swap.Id, cancellationToken);
        return ApiResponse<ShiftSwapDto>.Success(ToDto(saved!, caller), ShiftSwapMessages.Requested);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftSwapDto>> Handle(AnswerShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var (swap, caller) = await LoadAsync(request.Id, cancellationToken);
        if (swap == null) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotFound);
        if (!caller.CanAnswer(swap)) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotAllowed);

        var colleague = FullName(swap.Colleague);
        if (request.Accept)
        {
            swap.Accept(Clean(request.Note), Now);
            await _notifier.NotifyAsync(NotificationRecipients.Employees(swap.RequesterId), NotificationTexts.ShiftSwapAccepted(colleague, swap.SwapDate),
                cancellationToken);
            await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Shifts.Manage, swap.CompanyId),
                NotificationTexts.ShiftSwapWaitingHr(FullName(swap.Requester), colleague, swap.SwapDate), cancellationToken);
            return await SavedAsync(swap, caller, ShiftSwapMessages.Accepted, cancellationToken);
        }

        swap.Decline(Clean(request.Note), Now);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(swap.RequesterId), NotificationTexts.ShiftSwapDeclined(colleague, swap.SwapDate),
            cancellationToken);
        return await SavedAsync(swap, caller, ShiftSwapMessages.Declined, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftSwapDto>> Handle(ApproveShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var (swap, caller) = await LoadAsync(request.Id, cancellationToken);
        if (swap == null) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotFound);
        if (!caller.CanApprove(swap)) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotAllowed);
        if (swap.SwapDate < Today) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.DayPassed);

        // Both must still work the shifts they had when asked; otherwise HR rejects and they ask again.
        var requesterNow = await _shifts.GetActiveAssignmentAsync(swap.RequesterId, swap.SwapDate, cancellationToken);
        var colleagueNow = await _shifts.GetActiveAssignmentAsync(swap.ColleagueId, swap.SwapDate, cancellationToken);
        if (requesterNow?.ShiftId != swap.RequesterShiftId || colleagueNow?.ShiftId != swap.ColleagueShiftId)
        {
            return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.RosterChanged);
        }

        await ShiftPlacement.PlaceForDayAsync(_shifts, swap.RequesterId, swap.ColleagueShiftId, swap.SwapDate, cancellationToken);
        await ShiftPlacement.PlaceForDayAsync(_shifts, swap.ColleagueId, swap.RequesterShiftId, swap.SwapDate, cancellationToken);
        swap.Approve(caller.Name, Clean(request.Note), Now);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(swap.RequesterId, swap.ColleagueId), NotificationTexts.ShiftSwapApproved(swap.SwapDate),
            cancellationToken);
        return await SavedAsync(swap, caller, ShiftSwapMessages.Approved, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftSwapDto>> Handle(RejectShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var (swap, caller) = await LoadAsync(request.Id, cancellationToken);
        if (swap == null) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotFound);
        if (!caller.CanReject(swap)) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotAllowed);

        var note = Clean(request.Note);
        swap.Reject(caller.Name, note, Now);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(swap.RequesterId, swap.ColleagueId), NotificationTexts.ShiftSwapRejected(swap.SwapDate, note),
            cancellationToken);
        return await SavedAsync(swap, caller, ShiftSwapMessages.Rejected, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ShiftSwapDto>> Handle(CancelShiftSwapCommand request, CancellationToken cancellationToken)
    {
        var (swap, caller) = await LoadAsync(request.Id, cancellationToken);
        if (swap == null) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotFound);
        if (!caller.CanCancel(swap)) return ApiResponse<ShiftSwapDto>.Fail(ShiftSwapMessages.NotAllowed);

        swap.Cancel(Now);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(swap.ColleagueId), NotificationTexts.ShiftSwapCancelled(FullName(swap.Requester), swap.SwapDate),
            cancellationToken);
        return await SavedAsync(swap, caller, ShiftSwapMessages.Cancelled, cancellationToken);
    }
    #endregion
}
