using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Exits.Commands;
using Workora.Application.Features.Exits.Common;
using Workora.Application.Features.Exits.DTOs;
using Workora.Application.Features.Exits.Queries;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Exits.Handlers;

/// <summary>
/// Resignations and exits of the active company. An employee resigns and may withdraw until HR accepts; HR accepts it with the agreed last
/// working day or starts an exit itself (a resignation received another way, or a termination). The clearance steps are ticked (finance may
/// tick its own), every asset must be returned, and from the last working day HR completes it, which ends the employment. Nobody handles their
/// own exit.
/// </summary>
public class ExitHandlers :
    IRequestHandler<GetExitsQuery, ApiResponse<ExitListDto>>,
    IRequestHandler<GetExitQuery, ApiResponse<ExitDto>>,
    IRequestHandler<GetExitCandidatesQuery, ApiResponse<IReadOnlyList<ExitCandidateDto>>>,
    IRequestHandler<GetMyExitQuery, ApiResponse<MyExitDto>>,
    IRequestHandler<ResignCommand, ApiResponse<MyExitDto>>,
    IRequestHandler<WithdrawMyResignationCommand, ApiResponse<MyExitDto>>,
    IRequestHandler<StartExitCommand, ApiResponse<ExitDto>>,
    IRequestHandler<AcceptExitCommand, ApiResponse<ExitDto>>,
    IRequestHandler<WithdrawExitCommand, ApiResponse<ExitDto>>,
    IRequestHandler<MarkExitItemCommand, ApiResponse<ExitDto>>,
    IRequestHandler<CompleteExitCommand, ApiResponse<ExitDto>>
{
    private readonly IEmployeeExitRepository _exits;
    private readonly IEmployeeRepository _employees;
    private readonly IUserRepository _users;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ExitHandlers(IEmployeeExitRepository exits, IEmployeeRepository employees, IUserRepository users, ISelfServiceEmployeeResolver self,
        ICurrentUserService currentUser, ITenantContext tenant, IDateTimeProvider clock, INotifier notifier, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _exits = exits;
        _employees = employees;
        _users = users;
        _self = self;
        _currentUser = currentUser;
        _tenant = tenant;
        _clock = clock;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Who is asking and what they may do.</summary>
    private sealed record Caller(Employee? Employee, string Name, bool CanManage, bool CanSettle)
    {
        public bool IsOwn(EmployeeExit x) => Employee != null && x.EmployeeId == Employee.Id;

        public bool CanTick(EmployeeExit x, EmployeeExitItem i) => x.Status == ExitStatus.InClearance && !IsOwn(x)
            && (CanManage || (CanSettle && i.Area == ExitClearanceArea.Finance));
    }

    private async Task<Caller> CallerAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var name = employee != null ? $"{employee.FirstName} {employee.LastName}".Trim() : string.Empty;
        if (_currentUser.UserId is Guid uid)
        {
            var user = await _users.GetByUuidAsync(uid, cancellationToken);
            if (user != null) name = $"{user.FirstName} {user.LastName}".Trim();
        }
        if (name.Length > ExitLimits.NameMaxLength) name = name[..ExitLimits.NameMaxLength];
        return new Caller(employee, name, _currentUser.HasPermission(PolicyNames.Exits.Manage),
            _currentUser.HasPermission(PolicyNames.Exits.View) && _currentUser.HasPermission(PolicyNames.Payroll.Manage));
    }

    /// <summary>The active company, or null when there is none.</summary>
    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static string FullName(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private ExitDto ToDto(EmployeeExit x, Caller c, IReadOnlyList<AssetAssignment> assets)
    {
        var mine = assets.Where(a => a.EmployeeId == x.EmployeeId).ToList();
        var blocked = ExitRules.CompleteBlockedBy(x, mine.Count, Today);
        var items = x.Items.OrderBy(i => i.SortOrder)
            .Select(i => new ExitItemDto(i.Uuid, i.Area, i.Title, i.IsDone, i.DoneByName, i.DoneAt, i.Note, c.CanTick(x, i))).ToList();
        return new ExitDto(x.Uuid, x.Employee.Uuid, x.Employee.EmployeeCode, FullName(x.Employee), x.Employee.Department?.Name, x.Type, x.Status,
            x.RequestedLastDay, x.LastWorkingDay, x.Reason, x.SubmittedByName, x.SubmittedAt, x.AcceptedByName, x.AcceptedAt, x.HrNote,
            x.ClosedByName, x.ClosedAt, items, items.Count(i => i.IsDone),
            mine.Select(a => new ExitAssetDto(a.Asset.Uuid, a.Asset.Name, a.Asset.AssetTag, a.Asset.Category, a.AssignedDate)).ToList(),
            c.CanManage && !c.IsOwn(x) && x.Status == ExitStatus.Submitted,
            c.CanManage && !c.IsOwn(x) && x.IsOpen,
            c.CanManage && !c.IsOwn(x) && blocked == null,
            x.Status == ExitStatus.InClearance ? blocked : null);
    }

    private async Task<ExitDto> DtoAsync(EmployeeExit x, Caller c, CancellationToken cancellationToken) =>
        ToDto(x, c, await _exits.GetAssetsOutAsync(new[] { x.EmployeeId }, cancellationToken));

    private async Task<MyExitDto> MineAsync(Employee me, Caller c, CancellationToken cancellationToken)
    {
        var latest = await _exits.GetLatestForEmployeeAsync(me.Id, cancellationToken);
        var dto = latest == null ? null : await DtoAsync(latest, c, cancellationToken);
        return new MyExitDto(dto, !ExitRules.HasLeft(me) && latest?.IsOpen != true, latest?.Status == ExitStatus.Submitted);
    }

    #region Queries
    /// <inheritdoc />
    public async Task<ApiResponse<ExitListDto>> Handle(GetExitsQuery request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<ExitListDto>.Fail(ExitMessages.NoCompany);
        var caller = await CallerAsync(cancellationToken);
        var exits = await _exits.GetForCompanyAsync(companyId.Value, request.Status, cancellationToken);
        var assets = await _exits.GetAssetsOutAsync(exits.Where(x => x.IsOpen).Select(x => x.EmployeeId).Distinct().ToList(), cancellationToken);
        return ApiResponse<ExitListDto>.Success(new ExitListDto(exits.Select(x => ToDto(x, caller, x.IsOpen ? assets : [])).ToList(), caller.CanManage,
            exits.Count(x => x.Status == ExitStatus.Submitted), exits.Count(x => x.Status == ExitStatus.InClearance)), ExitMessages.Listed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExitDto>> Handle(GetExitQuery request, CancellationToken cancellationToken)
    {
        var (exit, caller, error) = await LoadAsync(request.Id, cancellationToken);
        return error != null ? ApiResponse<ExitDto>.Fail(error)
            : ApiResponse<ExitDto>.Success(await DtoAsync(exit!, caller!, cancellationToken), ExitMessages.Retrieved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ExitCandidateDto>>> Handle(GetExitCandidatesQuery request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<IReadOnlyList<ExitCandidateDto>>.Fail(ExitMessages.NoCompany);
        var caller = await CallerAsync(cancellationToken);
        var open = (await _exits.GetForCompanyAsync(companyId.Value, null, cancellationToken)).Where(x => x.IsOpen).Select(x => x.EmployeeId).ToHashSet();
        var list = (await _exits.GetCurrentEmployeesAsync(companyId.Value, cancellationToken))
            .Where(e => e.Id != caller.Employee?.Id)
            .Select(e => new ExitCandidateDto(e.Uuid, e.EmployeeCode, FullName(e), e.Department?.Name, open.Contains(e.Id))).ToList();
        return ApiResponse<IReadOnlyList<ExitCandidateDto>>.Success(list, ExitMessages.Listed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyExitDto>> Handle(GetMyExitQuery request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        if (caller.Employee == null) return ApiResponse<MyExitDto>.Fail(ExitMessages.NoEmployeeRecord);
        return ApiResponse<MyExitDto>.Success(await MineAsync(caller.Employee, caller, cancellationToken), ExitMessages.Retrieved);
    }
    #endregion

    #region The employee
    /// <inheritdoc />
    public async Task<ApiResponse<MyExitDto>> Handle(ResignCommand request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var me = caller.Employee;
        if (me == null) return ApiResponse<MyExitDto>.Fail(ExitMessages.NoEmployeeRecord);
        if (ExitRules.HasLeft(me)) return ApiResponse<MyExitDto>.Fail(string.Format(ExitMessages.AlreadyLeftFormat, FullName(me)));
        if (await _exits.HasOpenAsync(me.Id, cancellationToken))
            return ApiResponse<MyExitDto>.Fail(string.Format(ExitMessages.AlreadyOpenFormat, FullName(me)));
        var problem = ExitRules.LastDayProblem(me, request.LastWorkingDay, Today, mayBePast: false);
        if (problem != null) return FieldFail<MyExitDto>("lastWorkingDay", problem);

        var exit = EmployeeExit.Resign(me.CompanyId, me.Id, request.LastWorkingDay, request.Reason!.Trim(), caller.Name, _clock.UtcNow);
        await _exits.AddAsync(exit, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // HR decides; the manager hears about it too.
        var alsoManager = me.ManagerId is int m ? new[] { m } : Array.Empty<int>();
        await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Exits.Manage, me.CompanyId, alsoManager),
            NotificationTexts.ResignationReceived(FullName(me), request.LastWorkingDay), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<MyExitDto>.Success(await MineAsync(me, caller, cancellationToken), ExitMessages.Resigned);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyExitDto>> Handle(WithdrawMyResignationCommand request, CancellationToken cancellationToken)
    {
        var caller = await CallerAsync(cancellationToken);
        var me = caller.Employee;
        if (me == null) return ApiResponse<MyExitDto>.Fail(ExitMessages.NoEmployeeRecord);
        var latest = await _exits.GetLatestForEmployeeAsync(me.Id, cancellationToken);
        if (latest == null || !latest.IsOpen) return ApiResponse<MyExitDto>.Fail(ExitMessages.NotFound);
        if (latest.Status != ExitStatus.Submitted) return ApiResponse<MyExitDto>.Fail(ExitMessages.OnlyBeforeAccepted);

        latest.Withdraw(caller.Name, null, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<MyExitDto>.Success(await MineAsync(me, caller, cancellationToken), ExitMessages.ResignationWithdrawn);
    }
    #endregion

    #region HR
    /// <inheritdoc />
    public async Task<ApiResponse<ExitDto>> Handle(StartExitCommand request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<ExitDto>.Fail(ExitMessages.NoCompany);
        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null || employee.CompanyId != companyId) return FieldFail<ExitDto>("employeeId", ExitMessages.EmployeeNotFound);
        var caller = await CallerAsync(cancellationToken);
        if (employee.Id == caller.Employee?.Id) return FieldFail<ExitDto>("employeeId", ExitMessages.NotOwn);
        if (ExitRules.HasLeft(employee)) return FieldFail<ExitDto>("employeeId", string.Format(ExitMessages.AlreadyLeftFormat, FullName(employee)));
        if (await _exits.HasOpenAsync(employee.Id, cancellationToken))
            return FieldFail<ExitDto>("employeeId", string.Format(ExitMessages.AlreadyOpenFormat, FullName(employee)));
        var problem = ExitRules.LastDayProblem(employee, request.LastWorkingDay, Today, mayBePast: true);
        if (problem != null) return FieldFail<ExitDto>("lastWorkingDay", problem);

        var exit = EmployeeExit.Start(companyId.Value, employee.Id, request.Type, request.LastWorkingDay, request.Reason!.Trim(), caller.Name, _clock.UtcNow);
        await _exits.AddAsync(exit, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = (await _exits.GetInCompanyAsync(companyId.Value, exit.Id, cancellationToken))!;
        return ApiResponse<ExitDto>.Success(await DtoAsync(saved, caller, cancellationToken), ExitMessages.Started);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExitDto>> Handle(AcceptExitCommand request, CancellationToken cancellationToken)
    {
        var (exit, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<ExitDto>.Fail(error);
        if (caller!.IsOwn(exit!)) return ApiResponse<ExitDto>.Fail(ExitMessages.NotOwn);
        if (exit!.Status != ExitStatus.Submitted) return ApiResponse<ExitDto>.Fail(ExitMessages.NotWaiting);
        var problem = ExitRules.LastDayProblem(exit.Employee, request.LastWorkingDay, Today, mayBePast: true);
        if (problem != null) return FieldFail<ExitDto>("lastWorkingDay", problem);

        exit.Accept(request.LastWorkingDay, caller.Name, Clean(request.Note), _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(exit.EmployeeId),
            NotificationTexts.ResignationAccepted(FullName(exit.Employee), exit.LastWorkingDay), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ExitDto>.Success(await DtoAsync(exit, caller, cancellationToken), ExitMessages.Accepted);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExitDto>> Handle(WithdrawExitCommand request, CancellationToken cancellationToken)
    {
        var (exit, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<ExitDto>.Fail(error);
        if (caller!.IsOwn(exit!)) return ApiResponse<ExitDto>.Fail(ExitMessages.NotOwn);
        if (!exit!.IsOpen) return ApiResponse<ExitDto>.Fail(ExitMessages.NotOpen);

        var note = request.Note!.Trim();
        exit.Withdraw(caller.Name, note, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(exit.EmployeeId),
            NotificationTexts.ExitWithdrawn(FullName(exit.Employee), note), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ExitDto>.Success(await DtoAsync(exit, caller, cancellationToken), ExitMessages.Withdrawn);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExitDto>> Handle(MarkExitItemCommand request, CancellationToken cancellationToken)
    {
        var (exit, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<ExitDto>.Fail(error);
        var item = exit!.Items.FirstOrDefault(i => i.Uuid == request.ItemId);
        if (item == null) return ApiResponse<ExitDto>.Fail(ExitMessages.NotFound);
        if (exit.Status != ExitStatus.InClearance) return ApiResponse<ExitDto>.Fail(ExitMessages.NotInClearance);
        if (!caller!.CanTick(exit, item)) return ApiResponse<ExitDto>.Fail(caller.IsOwn(exit) ? ExitMessages.NotOwn : ExitMessages.CannotTick);

        item.Mark(request.Done, caller.Name, Clean(request.Note), _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ExitDto>.Success(await DtoAsync(exit, caller, cancellationToken), ExitMessages.StepUpdated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExitDto>> Handle(CompleteExitCommand request, CancellationToken cancellationToken)
    {
        var (exit, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<ExitDto>.Fail(error);
        if (caller!.IsOwn(exit!)) return ApiResponse<ExitDto>.Fail(ExitMessages.NotOwn);
        var assets = await _exits.GetAssetsOutAsync(new[] { exit!.EmployeeId }, cancellationToken);
        var blocked = ExitRules.CompleteBlockedBy(exit, assets.Count, Today);
        if (blocked != null) return ApiResponse<ExitDto>.Fail(blocked);

        var employee = await _employees.GetWithFullDetailsAsync(exit.EmployeeId, cancellationToken);
        if (employee == null) return ApiResponse<ExitDto>.Fail(ExitMessages.EmployeeNotFound);
        if (ExitRules.HasLeft(employee)) return ApiResponse<ExitDto>.Fail(string.Format(ExitMessages.AlreadyLeftFormat, FullName(employee)));
        if (exit.Type == ExitType.Resignation) employee.Resign(exit.LastWorkingDay, exit.Reason);
        else employee.Terminate(exit.LastWorkingDay, exit.Reason);
        exit.Complete(caller.Name, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ExitDto>.Success(ToDto(exit, caller, assets), ExitMessages.Completed);
    }
    #endregion

    /// <summary>An exit of the active company; another company's is not found.</summary>
    private async Task<(EmployeeExit? Exit, Caller? Caller, string? Error)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return (null, null, ExitMessages.NoCompany);
        var exit = await _exits.GetInCompanyAsync(companyId.Value, await _ids.IdOrNoMatchAsync<EmployeeExit>(id, cancellationToken), cancellationToken);
        return exit == null ? (null, null, ExitMessages.NotFound) : (exit, await CallerAsync(cancellationToken), null);
    }
}
