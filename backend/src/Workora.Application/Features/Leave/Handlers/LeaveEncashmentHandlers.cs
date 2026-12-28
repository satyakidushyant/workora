using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Leave encashment: an employee asks to be paid for unused days of an encashable leave type from this year's balance;
/// the days are held while HR decides, used when approved and paid with the next regular payroll.
/// </summary>
public class LeaveEncashmentHandlers :
    IRequestHandler<GetLeaveEncashmentsQuery, ApiResponse<LeaveEncashmentListDto>>,
    IRequestHandler<GetLeaveEncashmentOptionsQuery, ApiResponse<LeaveEncashmentOptionsDto>>,
    IRequestHandler<AskLeaveEncashmentCommand, ApiResponse<LeaveEncashmentDto>>,
    IRequestHandler<ApproveLeaveEncashmentCommand, ApiResponse<LeaveEncashmentDto>>,
    IRequestHandler<RejectLeaveEncashmentCommand, ApiResponse<LeaveEncashmentDto>>,
    IRequestHandler<CancelLeaveEncashmentCommand, ApiResponse<LeaveEncashmentDto>>
{
    private readonly ILeaveEncashmentRepository _encashments;
    private readonly ILeaveRequestRepository _leave;
    private readonly ILeaveBalanceRepository _balances;
    private readonly ILeaveYears _leaveYears;
    private readonly ISalaryStructureRepository _salaries;
    private readonly IUserRepository _users;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Creates the handlers.</summary>
    public LeaveEncashmentHandlers(ILeaveEncashmentRepository encashments, ILeaveRequestRepository leave, ILeaveBalanceRepository balances, ILeaveYears leaveYears,
        ISalaryStructureRepository salaries, IUserRepository users, ISelfServiceEmployeeResolver self, ICurrentUserService currentUser,
        ITenantContext tenant, IDateTimeProvider clock, INotifier notifier, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _encashments = encashments;
        _leave = leave;
        _balances = balances;
        _leaveYears = leaveYears;
        _salaries = salaries;
        _users = users;
        _self = self;
        _currentUser = currentUser;
        _tenant = tenant;
        _clock = clock;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    private sealed record Caller(Employee? Employee, string Name, bool IsHr)
    {
        private bool IsOwn(LeaveEncashment e) => Employee != null && e.EmployeeId == Employee.Id;

        public bool CanSee(LeaveEncashment e) => IsHr || IsOwn(e);

        public bool CanDecide(LeaveEncashment e) => IsHr && e.IsPending && !IsOwn(e);

        public bool CanCancel(LeaveEncashment e) => e.IsPending && IsOwn(e);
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
        if (name.Length > LeaveEncashmentLimits.NameMaxLength) name = name[..LeaveEncashmentLimits.NameMaxLength];
        return new Caller(employee, name, _currentUser.HasPermission(PolicyNames.Leave.Manage));
    }

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static string FullName(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    private static string Days(decimal d) => d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static bool HasLeft(Employee e, DateOnly day) =>
        e.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated || (e.TerminationDate.HasValue && e.TerminationDate.Value < day);

    private static LeaveEncashmentDto Map(LeaveEncashment e, Caller c, LeaveYear leaveYear, IReadOnlyDictionary<int, Guid> runs) => new(
        e.Uuid, e.Employee.Uuid, FullName(e.Employee), e.Employee.EmployeeCode, e.LeaveType.Uuid, e.LeaveType.Name, e.LeaveType.Code, e.Year, e.Days,
        e.Reason, e.Status, e.RequestedAt, e.DecidedByName, e.DecidedAt, e.DecisionNote, runs.PaidBy(e.PayrollRunId), e.PaidAmount,
        c.CanDecide(e), c.CanDecide(e), c.CanCancel(e), leaveYear.Name(e.Year));

    private async Task<List<LeaveEncashmentDto>> ToDtosAsync(IReadOnlyCollection<LeaveEncashment> items, Caller caller, LeaveYear leaveYear, CancellationToken cancellationToken)
    {
        var runs = await _ids.FindRunUuidsAsync(items.Select(e => e.PayrollRunId), cancellationToken);
        return items.Select(e => Map(e, caller, leaveYear, runs)).ToList();
    }

    // Days of a type the employee may still encash this year, and why not more.
    private sealed record Room(decimal Available, decimal Used, decimal MaxNow, bool HasPending);

    private async Task<Room> RoomAsync(Employee employee, LeaveType type, int year, CancellationToken cancellationToken)
    {
        var balance = await _balances.GetBalanceAsync(employee.Id, type.Id, year, cancellationToken);
        var leaveYear = await _leaveYears.ForCompanyAsync(employee.CompanyId, cancellationToken);
        var available = balance?.AvailableDays ?? LeaveAccrual.Opening(type, year, Today, leaveYear);
        var standing = (await _encashments.GetStandingAsync(employee.Id, year, cancellationToken)).Where(e => e.LeaveTypeId == type.Id).ToList();
        var used = standing.Sum(e => e.Days);
        var maxNow = Math.Max(0m, Math.Min(type.EncashMaxDaysPerYear - used, available - type.EncashMinBalance));
        maxNow = Math.Floor(maxNow * 2) / 2;
        return new Room(available, used, maxNow, standing.Any(e => e.IsPending));
    }

    private async Task<(LeaveEncashment? Item, Caller Caller)> LoadAsync(Guid uuid, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var companyId = ActiveCompanyId() ?? caller.Employee?.CompanyId;
        var item = companyId == null ? null : await _encashments.GetInCompanyAsync(companyId.Value, await _ids.IdOrNoMatchAsync<LeaveEncashment>(uuid, cancellationToken), cancellationToken);
        return (item != null && caller.CanSee(item) ? item : null, caller);
    }

    private async Task<ApiResponse<LeaveEncashmentDto>> SavedAsync(LeaveEncashment item, Caller caller, string message, CancellationToken cancellationToken)
    {
        _encashments.Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<LeaveEncashmentDto>.Success((await ToDtosAsync([item], caller, await _leaveYears.ForCompanyAsync(item.CompanyId, cancellationToken), cancellationToken))[0], message);
    }

    #region Queries
    /// <inheritdoc />
    public async Task<ApiResponse<LeaveEncashmentListDto>> Handle(GetLeaveEncashmentsQuery request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var companyId = ActiveCompanyId() ?? caller.Employee?.CompanyId;
        if (companyId == null) return ApiResponse<LeaveEncashmentListDto>.Fail(LeaveEncashmentMessages.NoCompany);
        var canAsk = caller.Employee != null && caller.Employee.CompanyId == companyId;
        if (!caller.IsHr && caller.Employee == null)
        {
            return ApiResponse<LeaveEncashmentListDto>.Success(new LeaveEncashmentListDto(Array.Empty<LeaveEncashmentDto>(), false, false, 0), LeaveEncashmentMessages.Listed);
        }

        var items = await _encashments.GetForCompanyAsync(companyId.Value, request.Status, caller.IsHr ? null : caller.Employee!.Id, cancellationToken);
        var visible = items.Where(caller.CanSee).ToList();
        var leaveYear = await _leaveYears.ForCompanyAsync(companyId.Value, cancellationToken);
        return ApiResponse<LeaveEncashmentListDto>.Success(new LeaveEncashmentListDto(
            await ToDtosAsync(visible, caller, leaveYear, cancellationToken), caller.IsHr, canAsk, visible.Count(caller.CanDecide)), LeaveEncashmentMessages.Listed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveEncashmentOptionsDto>> Handle(GetLeaveEncashmentOptionsQuery request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var me = caller.Employee;
        if (me == null || HasLeft(me, Today))
        {
            return ApiResponse<LeaveEncashmentOptionsDto>.Success(
                new LeaveEncashmentOptionsDto(false, Today.Year, null, Array.Empty<EncashableLeaveDto>()), LeaveEncashmentMessages.OptionsListed);
        }

        var leaveYear = await _leaveYears.ForCompanyAsync(me.CompanyId, cancellationToken);
        var year = leaveYear.KeyOf(Today);

        var types = (await _leave.GetLeaveTypesAsync(me.CompanyId, cancellationToken)).Where(t => t.IsActive && t.IsEncashable).OrderBy(t => t.Name);
        var rows = new List<EncashableLeaveDto>();
        foreach (var t in types)
        {
            var room = await RoomAsync(me, t, year, cancellationToken);
            rows.Add(new EncashableLeaveDto(t.Uuid, t.Name, t.Code, room.Available, t.EncashMinBalance, t.EncashMaxDaysPerYear, room.Used, room.MaxNow, room.HasPending));
        }

        var salary = await _salaries.GetActiveEmployeeAssignmentAsync(me.Id, Today, cancellationToken);
        decimal? perDay = salary == null ? null : PayrollAdjustments.EncashmentAmount(salary.BaseSalary, 1m);
        return ApiResponse<LeaveEncashmentOptionsDto>.Success(new LeaveEncashmentOptionsDto(true, year, perDay, rows, leaveYear.Name(year)), LeaveEncashmentMessages.OptionsListed);
    }
    #endregion

    #region Commands
    /// <inheritdoc />
    public async Task<ApiResponse<LeaveEncashmentDto>> Handle(AskLeaveEncashmentCommand request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var me = caller.Employee;
        if (me == null) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.OnlyEmployeesCanAsk);
        if (HasLeft(me, Today)) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.YouHaveLeft);

        var type = await _leave.GetLeaveTypeByIdAsync(await _ids.IdOrNoMatchAsync<LeaveType>(request.LeaveTypeId, cancellationToken), cancellationToken);
        if (type == null || type.CompanyId != me.CompanyId || !type.IsActive)
            return FieldFail<LeaveEncashmentDto>("leaveTypeId", LeaveEncashmentMessages.ChooseLeaveType);
        if (!type.IsEncashable)
            return FieldFail<LeaveEncashmentDto>("leaveTypeId", LeaveEncashmentMessages.ThisLeaveCannotBeEncashed);

        var leaveYear = await _leaveYears.ForCompanyAsync(me.CompanyId, cancellationToken);
        var year = leaveYear.KeyOf(Today);
        var room = await RoomAsync(me, type, year, cancellationToken);
        if (room.HasPending)
            return FieldFail<LeaveEncashmentDto>("leaveTypeId", LeaveEncashmentMessages.AlreadyWaitingForThisLeave);
        if (request.Days > type.EncashMaxDaysPerYear - room.Used)
            return FieldFail<LeaveEncashmentDto>("days", string.Format(LeaveEncashmentMessages.AtMostThisYearFormat, Math.Max(0m, type.EncashMaxDaysPerYear - room.Used)));
        if (request.Days > room.Available - type.EncashMinBalance)
            return FieldFail<LeaveEncashmentDto>("days", string.Format(LeaveEncashmentMessages.MustKeepFormat, room.Available, type.EncashMinBalance, room.MaxNow));

        var balance = await _balances.GetBalanceAsync(me.Id, type.Id, year, cancellationToken);
        if (balance == null)
        {
            balance = LeaveAccrual.NewBalance(me.Id, type, year, Today, leaveYear);
            await _balances.AddAsync(balance, cancellationToken);
        }

        balance.ReserveDays(request.Days);
        var item = LeaveEncashment.Ask(me.CompanyId, me.Id, type.Id, year, request.Days, request.Reason, _clock.UtcNow);
        await _encashments.AddAsync(item, cancellationToken);
        await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Leave.Manage, me.CompanyId),
            NotificationTexts.EncashmentAsked(FullName(me), Days(request.Days), type.Name), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _encashments.GetInCompanyAsync(me.CompanyId, item.Id, cancellationToken);
        return ApiResponse<LeaveEncashmentDto>.Success((await ToDtosAsync([saved!], caller, leaveYear, cancellationToken))[0], LeaveEncashmentMessages.Asked);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveEncashmentDto>> Handle(ApproveLeaveEncashmentCommand request, CancellationToken cancellationToken)
    {
        var (item, caller) = await LoadAsync(request.Id, cancellationToken);
        if (item == null) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotFound);
        if (!item.IsPending) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotWaiting);
        if (!caller.CanDecide(item)) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotYours);

        // The days are already held; the balance may have fallen below what must be kept since (allocation changed).
        var balance = await _balances.GetBalanceAsync(item.EmployeeId, item.LeaveTypeId, item.Year, cancellationToken);
        var left = balance?.AvailableDays ?? 0m;
        if (balance == null || left < item.LeaveType.EncashMinBalance)
            return ApiResponse<LeaveEncashmentDto>.Fail(string.Format(LeaveEncashmentMessages.NoLongerEnoughBalanceFormat, left + item.Days, item.LeaveType.EncashMinBalance));

        balance.ApplyEncashment(item.Days);
        item.Approve(caller.Name, request.Note, _clock.UtcNow);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(item.EmployeeId),
            NotificationTexts.EncashmentApproved(Days(item.Days), item.LeaveType.Name), cancellationToken);
        return await SavedAsync(item, caller, LeaveEncashmentMessages.Approved, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveEncashmentDto>> Handle(RejectLeaveEncashmentCommand request, CancellationToken cancellationToken)
    {
        var (item, caller) = await LoadAsync(request.Id, cancellationToken);
        if (item == null) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotFound);
        if (!item.IsPending) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotWaiting);
        if (!caller.CanDecide(item)) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotYours);

        (await _balances.GetBalanceAsync(item.EmployeeId, item.LeaveTypeId, item.Year, cancellationToken))?.ReleaseDays(item.Days);
        item.Reject(caller.Name, request.Note, _clock.UtcNow);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(item.EmployeeId),
            NotificationTexts.EncashmentRejected(Days(item.Days), item.LeaveType.Name, request.Note), cancellationToken);
        return await SavedAsync(item, caller, LeaveEncashmentMessages.Rejected, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveEncashmentDto>> Handle(CancelLeaveEncashmentCommand request, CancellationToken cancellationToken)
    {
        var (item, caller) = await LoadAsync(request.Id, cancellationToken);
        if (item == null) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotFound);
        if (!item.IsPending) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.NotWaiting);
        if (!caller.CanCancel(item)) return ApiResponse<LeaveEncashmentDto>.Fail(LeaveEncashmentMessages.OnlyTheRequesterCanWithdraw);

        (await _balances.GetBalanceAsync(item.EmployeeId, item.LeaveTypeId, item.Year, cancellationToken))?.ReleaseDays(item.Days);
        item.Cancel(caller.Name, _clock.UtcNow);
        return await SavedAsync(item, caller, LeaveEncashmentMessages.Cancelled, cancellationToken);
    }
    #endregion
}
