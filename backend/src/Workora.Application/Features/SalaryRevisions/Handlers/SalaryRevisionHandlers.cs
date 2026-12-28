using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.SalaryRevisions.Commands;
using Workora.Application.Features.SalaryRevisions.Common;
using Workora.Application.Features.SalaryRevisions.DTOs;
using Workora.Application.Features.SalaryRevisions.Queries;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SalaryRevisions.Handlers;

/// <summary>
/// Salary revisions of the active company: a manager proposes one for a direct report (HR and finance for anyone), HR reviews it and
/// finance approves it, which ends the salary in force the day before and starts the new one. Nobody proposes or decides on their own salary.
/// </summary>
public class SalaryRevisionHandlers :
    IRequestHandler<GetSalaryRevisionsQuery, ApiResponse<SalaryRevisionListDto>>,
    IRequestHandler<GetSalaryRevisionOptionsQuery, ApiResponse<SalaryRevisionOptionsDto>>,
    IRequestHandler<ProposeSalaryRevisionCommand, ApiResponse<SalaryRevisionDto>>,
    IRequestHandler<ForwardSalaryRevisionCommand, ApiResponse<SalaryRevisionDto>>,
    IRequestHandler<ApproveSalaryRevisionCommand, ApiResponse<SalaryRevisionDto>>,
    IRequestHandler<RejectSalaryRevisionCommand, ApiResponse<SalaryRevisionDto>>,
    IRequestHandler<CancelSalaryRevisionCommand, ApiResponse<SalaryRevisionDto>>
{
    private readonly ISalaryRevisionRepository _revisions;
    private readonly ISalaryStructureRepository _structures;
    private readonly IEmployeeRepository _employees;
    private readonly IUserRepository _users;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPayrollRepository _payroll;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public SalaryRevisionHandlers(ISalaryRevisionRepository revisions, ISalaryStructureRepository structures, IEmployeeRepository employees,
        IUserRepository users, ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, ITenantContext tenant, IDateTimeProvider clock,
        INotifier notifier, IUnitOfWork unitOfWork, IPayrollRepository payroll, IEntityIdResolver ids)
    {
        _ids = ids;
        _revisions = revisions;
        _structures = structures;
        _employees = employees;
        _users = users;
        _self = self;
        _currentUser = currentUser;
        _tenant = tenant;
        _clock = clock;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
        _payroll = payroll;
    }

    /// <summary>Who is asking and what they may do.</summary>
    private sealed record Caller(int? EmployeeId, Guid? UserId, string Name, bool CanSeeAll, bool CanPropose, bool CanReview, bool CanApprove)
    {
        public bool CanProposeFor(Employee e) =>
            e.Id != EmployeeId && (CanReview || CanApprove || (CanPropose && EmployeeId.HasValue && e.ManagerId == EmployeeId));

        public bool CanSee(SalaryRevision r) =>
            CanSeeAll || (UserId.HasValue && r.ProposedByUserId == UserId) || (EmployeeId.HasValue && r.Employee.ManagerId == EmployeeId);

        public bool IsOwn(SalaryRevision r) => r.EmployeeId == EmployeeId;

        public bool CanForward(SalaryRevision r) => r.Status == SalaryRevisionStatus.PendingHr && CanReview && !IsOwn(r);

        public bool CanApproveIt(SalaryRevision r) => r.Status == SalaryRevisionStatus.PendingFinance && CanApprove && !IsOwn(r);

        public bool CanReject(SalaryRevision r) => !IsOwn(r)
            && ((r.Status == SalaryRevisionStatus.PendingHr && CanReview) || (r.Status == SalaryRevisionStatus.PendingFinance && CanApprove));

        public bool CanCancel(SalaryRevision r) => r.IsPending && UserId.HasValue && r.ProposedByUserId == UserId;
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
        if (name.Length > SalaryRevisionLimits.NameMaxLength) name = name[..SalaryRevisionLimits.NameMaxLength];
        return new Caller(employee?.Id, _currentUser.UserId, name, _currentUser.HasPermission(PolicyNames.Salary.View),
            _currentUser.HasPermission(PolicyNames.Salary.Propose), _currentUser.HasPermission(PolicyNames.Salary.Review),
            _currentUser.HasPermission(PolicyNames.Salary.Manage));
    }

    /// <summary>The active company, or null when there is none.</summary>
    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static string FullName(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    private static SalaryRevisionDto Map(SalaryRevision r, Caller c, IReadOnlyDictionary<int, Guid> runs) => new(
        r.Uuid, r.Employee.Uuid, r.Employee.EmployeeCode, FullName(r.Employee), r.Employee.Department?.Name,
        r.Kind, r.Value, r.CurrentSalary, r.NewSalary, r.NewSalary - r.CurrentSalary, SalaryRevisionRules.ChangePercent(r.CurrentSalary, r.NewSalary),
        r.CurrentStructure.Name, r.NewStructure?.Name, r.EffectiveFrom, r.Reason, r.Status,
        r.ProposedByName, r.ProposedAt, r.HrReviewedByName, r.HrReviewedAt, r.HrNote, r.DecidedByName, r.DecidedAt, r.DecisionNote,
        c.CanForward(r), c.CanApproveIt(r), c.CanReject(r), c.CanCancel(r),
        r.Arrears.OrderBy(a => a.PeriodYear).ThenBy(a => a.PeriodMonth)
            .Select(a => new SalaryArrearDto(a.PeriodYear, a.PeriodMonth, SalaryRevisionRules.MonthName(a.PeriodYear * 12 + a.PeriodMonth - 1), a.PaidDays,
                a.PaidGross, a.RevisedGross, a.Amount, runs.PaidBy(a.PayrollRunId))).ToList(),
        r.Arrears.Sum(a => a.Amount));

    private async Task<List<SalaryRevisionDto>> ToDtosAsync(IReadOnlyCollection<SalaryRevision> revisions, Caller caller, CancellationToken cancellationToken)
    {
        var runs = await _ids.FindRunUuidsAsync(revisions.SelectMany(r => r.Arrears).Select(a => a.PayrollRunId), cancellationToken);
        return revisions.Select(r => Map(r, caller, runs)).ToList();
    }

    private async Task<SalaryRevisionDto> ToDtoAsync(SalaryRevision revision, Caller caller, CancellationToken cancellationToken) =>
        (await ToDtosAsync([revision], caller, cancellationToken))[0];

    /// <summary>
    /// The date rules every revision meets when proposed and again when approved: the employee is still employed then, it is not before
    /// joining, not too far ahead, not in a paid month, and no later salary starts on or after it.
    /// </summary>
    private async Task<(string Field, string Message)?> DateProblemAsync(Employee employee, DateOnly from, CancellationToken cancellationToken)
    {
        var name = FullName(employee);
        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated
            || (employee.TerminationDate.HasValue && employee.TerminationDate.Value < from))
            return ("employeeId", string.Format(SalaryRevisionMessages.HasLeftFormat, name));
        if (from < employee.HireDate)
            return ("effectiveFrom", string.Format(SalaryRevisionMessages.BeforeJoiningFormat, name, SalaryRevisionRules.Day(employee.HireDate)));
        if (from > Today.AddDays(SalaryRevisionLimits.MaxDaysAhead))
            return ("effectiveFrom", string.Format(SalaryRevisionMessages.TooFarAheadFormat, SalaryRevisionLimits.MaxDaysAhead));
        // A paid month may be revised (its arrears are paid later), up to a year back.
        var lastPaid = await _revisions.GetLastPaidPeriodAsync(employee.CompanyId, cancellationToken);
        var earliest = SalaryRevisionRules.EarliestArrearsDay(Today);
        if (from < SalaryRevisionRules.FirstOpenDay(lastPaid) && from < earliest)
            return ("effectiveFrom", string.Format(SalaryRevisionMessages.TooFarBackFormat, SalaryRevisionLimits.MaxArrearMonths, SalaryRevisionRules.Day(earliest)));
        if (await _structures.HasAssignmentStartingFromAsync(employee.Id, from, cancellationToken))
            return ("effectiveFrom", string.Format(SalaryRevisionMessages.LaterSalaryFormat, name, SalaryRevisionRules.Day(from)));
        return null;
    }

    // Only a raise reaches back into a paid month: nothing is recovered from pay already made.
    private async Task<string?> CutProblemAsync(int companyId, DateOnly from, decimal current, decimal next, CancellationToken cancellationToken)
    {
        if (next >= current) return null;
        var lastPaid = await _revisions.GetLastPaidPeriodAsync(companyId, cancellationToken);
        var open = SalaryRevisionRules.FirstOpenDay(lastPaid);
        return from < open
            ? string.Format(SalaryRevisionMessages.PayrollPaidFormat, SalaryRevisionRules.MonthName(lastPaid!.Value), SalaryRevisionRules.Day(open))
            : null;
    }

    // The employee's months paid by an approved regular payroll from the revision's month on, and what the revision adds to each.
    private async Task<List<SalaryArrear>> ArrearsAsync(SalaryRevision r, EmployeeSalaryAssignment current, CancellationToken cancellationToken)
    {
        var from = r.EffectiveFrom;
        var slips = (await _payroll.GetEmployeePayslipsForPeriodAsync(r.EmployeeId, from.Year * 12 + from.Month, int.MaxValue, cancellationToken))
            ?? (IReadOnlyList<Payslip>)Array.Empty<Payslip>();
        var paid = slips.Where(p => p.PayrollRun is { IsOffCycle: false, Status: PayrollStatus.Approved or PayrollStatus.Disbursed }).ToList();
        if (paid.Count == 0) return new List<SalaryArrear>();

        var newStructure = r.NewStructureId is int id ? await _structures.GetWithComponentsAsync(id, cancellationToken) : current.SalaryStructure;
        var months = paid.Select(p => new SalaryRevisionRules.PaidMonth(p.PayrollRun.PeriodYear, p.PayrollRun.PeriodMonth,
            p.PaidDays ?? PayrollCalculator.PaidDays(p.PayrollRun.PeriodYear, p.PayrollRun.PeriodMonth, r.Employee.HireDate, r.Employee.TerminationDate).PaidDays));
        var now = _clock.UtcNow;
        return SalaryRevisionRules.Arrears(months, current.BaseSalary, SalaryRevisionRules.Components(current.SalaryStructure), r.NewSalary,
                SalaryRevisionRules.Components(newStructure))
            .Select(a => SalaryArrear.Create(r.CompanyId, r.EmployeeId, a.Year, a.Month, a.PaidDays, a.PaidGross, a.RevisedGross, now))
            .ToList();
    }

    #region Queries
    /// <inheritdoc />
    public async Task<ApiResponse<SalaryRevisionListDto>> Handle(GetSalaryRevisionsQuery request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<SalaryRevisionListDto>.Fail(SalaryRevisionMessages.NoCompany);
        var caller = await CallerAsync(cancellationToken);
        var visible = (await _revisions.GetForCompanyAsync(companyId.Value, request.Status, await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken), cancellationToken))
            .Where(caller.CanSee).ToList();
        var items = await ToDtosAsync(visible, caller, cancellationToken);
        return ApiResponse<SalaryRevisionListDto>.Success(new SalaryRevisionListDto(items, caller.CanSeeAll, caller.CanReview, caller.CanApprove,
            visible.Count(r => r.Status == SalaryRevisionStatus.PendingHr), visible.Count(r => r.Status == SalaryRevisionStatus.PendingFinance)),
            SalaryRevisionMessages.Listed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryRevisionOptionsDto>> Handle(GetSalaryRevisionOptionsQuery request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<SalaryRevisionOptionsDto>.Fail(SalaryRevisionMessages.NoCompany);
        var caller = await CallerAsync(cancellationToken);
        var employees = (await _revisions.GetEmployeesAsync(companyId.Value, cancellationToken)).Where(caller.CanProposeFor).ToList();
        var salaries = (await _revisions.GetAssignmentsOnAsync(companyId.Value, Today, cancellationToken))
            .GroupBy(a => a.EmployeeId).ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.EffectiveFrom).First());
        var open = await _revisions.GetEmployeesWithOpenRevisionAsync(companyId.Value, cancellationToken);
        var candidates = employees.Select(e =>
        {
            salaries.TryGetValue(e.Id, out var a);
            return new SalaryRevisionCandidateDto(e.Uuid, e.EmployeeCode, FullName(e), e.Department?.Name, a?.BaseSalary, a?.SalaryStructure?.Uuid,
                a?.SalaryStructure?.Name, open.Contains(e.Id));
        }).ToList();
        var structures = (await _structures.GetByCompanyIdAsync(companyId.Value, cancellationToken))
            .Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => new SalaryStructureOptionDto(s.Uuid, s.Name)).ToList();
        var lastPaid = await _revisions.GetLastPaidPeriodAsync(companyId.Value, cancellationToken);
        var firstOpen = SalaryRevisionRules.FirstOpenDay(lastPaid);
        var earliest = SalaryRevisionRules.EarliestArrearsDay(Today);
        return ApiResponse<SalaryRevisionOptionsDto>.Success(new SalaryRevisionOptionsDto(candidates, structures,
            lastPaid.HasValue ? (firstOpen < earliest ? firstOpen : earliest) : null,
            lastPaid.HasValue ? SalaryRevisionRules.MonthName(lastPaid.Value) : null,
            lastPaid.HasValue ? firstOpen : null), SalaryRevisionMessages.OptionsListed);
    }
    #endregion

    #region Commands
    /// <inheritdoc />
    public async Task<ApiResponse<SalaryRevisionDto>> Handle(ProposeSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return ApiResponse<SalaryRevisionDto>.Fail(SalaryRevisionMessages.NoCompany);
        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null || employee.CompanyId != companyId)
            return FieldFail<SalaryRevisionDto>("employeeId", SalaryRevisionMessages.EmployeeNotFound);
        var caller = await CallerAsync(cancellationToken);
        if (employee.Id == caller.EmployeeId) return FieldFail<SalaryRevisionDto>("employeeId", SalaryRevisionMessages.NotYourOwn);
        if (!caller.CanProposeFor(employee)) return FieldFail<SalaryRevisionDto>("employeeId", SalaryRevisionMessages.NotYourReport);

        var problem = await DateProblemAsync(employee, request.EffectiveFrom, cancellationToken);
        if (problem is { } p) return FieldFail<SalaryRevisionDto>(p.Field, p.Message);
        if ((await _revisions.GetEmployeesWithOpenRevisionAsync(companyId.Value, cancellationToken)).Contains(employee.Id))
            return FieldFail<SalaryRevisionDto>("employeeId", string.Format(SalaryRevisionMessages.AlreadyOpenFormat, FullName(employee)));

        var current = await _structures.GetActiveEmployeeAssignmentAsync(employee.Id, request.EffectiveFrom, cancellationToken);
        if (current == null)
            return FieldFail<SalaryRevisionDto>("effectiveFrom",
                string.Format(SalaryRevisionMessages.NoSalaryFormat, FullName(employee), SalaryRevisionRules.Day(request.EffectiveFrom)));

        int? newStructureId = null;
        if (request.NewStructureId is Guid structureUuid)
        {
            // An unknown structure is an error, not "keep the present one".
            var structureId = await _ids.IdOrNoMatchAsync<SalaryStructure>(structureUuid, cancellationToken);
            if (structureId != current.SalaryStructureId)
            {
                var structure = await _structures.GetByIdAsync(structureId, cancellationToken);
                if (structure == null || structure.CompanyId != companyId || !structure.IsActive)
                    return FieldFail<SalaryRevisionDto>("newStructureId", SalaryRevisionMessages.StructureNotFound);
                newStructureId = structure.Id;
            }
        }

        var newSalary = SalaryRevisionRules.NewSalary(current.BaseSalary, request.Kind, request.Value);
        if (newSalary <= 0m || newSalary >= SalaryRevisionLimits.MaxSalary)
            return FieldFail<SalaryRevisionDto>("value",
                string.Format(SalaryRevisionMessages.NewSalaryRangeFormat, CompanySettingCatalog.Amount(SalaryRevisionLimits.MaxSalary)));
        if (newSalary == current.BaseSalary && newStructureId == null) return FieldFail<SalaryRevisionDto>("value", SalaryRevisionMessages.NoChange);
        if (await CutProblemAsync(companyId.Value, request.EffectiveFrom, current.BaseSalary, newSalary, cancellationToken) is { } cut)
            return FieldFail<SalaryRevisionDto>("effectiveFrom", cut);

        var revision = SalaryRevision.Propose(companyId.Value, employee.Id, request.Kind, request.Value, current.BaseSalary, newSalary,
            current.SalaryStructureId, newStructureId, request.EffectiveFrom, request.Reason!.Trim(), caller.UserId, caller.EmployeeId, caller.Name,
            _clock.UtcNow, reviewedByProposer: caller.CanReview);
        await _revisions.AddAsync(revision, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = (await _revisions.GetInCompanyAsync(companyId.Value, revision.Id, cancellationToken))!;
        await NotifyDeciders(saved, cancellationToken);
        return ApiResponse<SalaryRevisionDto>.Success(await ToDtoAsync(saved, caller, cancellationToken),
            saved.Status == SalaryRevisionStatus.PendingFinance ? SalaryRevisionMessages.ProposedToFinance : SalaryRevisionMessages.Proposed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryRevisionDto>> Handle(ForwardSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var (revision, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<SalaryRevisionDto>.Fail(error);
        if (revision!.Status != SalaryRevisionStatus.PendingHr) return ApiResponse<SalaryRevisionDto>.Fail(SalaryRevisionMessages.NotWaitingForHr);
        if (!caller!.CanForward(revision)) return ApiResponse<SalaryRevisionDto>.Fail(Refusal(revision, caller));

        revision.Forward(caller.Name, Clean(request.Note), _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await NotifyDeciders(revision, cancellationToken);
        return ApiResponse<SalaryRevisionDto>.Success(await ToDtoAsync(revision, caller, cancellationToken), SalaryRevisionMessages.Forwarded);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryRevisionDto>> Handle(ApproveSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var (revision, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<SalaryRevisionDto>.Fail(error);
        if (revision!.Status != SalaryRevisionStatus.PendingFinance) return ApiResponse<SalaryRevisionDto>.Fail(SalaryRevisionMessages.NotWaitingForFinance);
        if (!caller!.CanApproveIt(revision)) return ApiResponse<SalaryRevisionDto>.Fail(Refusal(revision, caller));

        // The dates are checked again: payroll may have been approved, or another salary assigned, since it was proposed.
        var problem = await DateProblemAsync(revision.Employee, revision.EffectiveFrom, cancellationToken);
        if (problem is { } p) return FieldFail<SalaryRevisionDto>(p.Field, p.Message);
        var current = await _structures.GetActiveEmployeeAssignmentAsync(revision.EmployeeId, revision.EffectiveFrom, cancellationToken);
        if (current == null || current.BaseSalary != revision.CurrentSalary || current.SalaryStructureId != revision.CurrentStructureId)
            return ApiResponse<SalaryRevisionDto>.Fail(SalaryRevisionMessages.SalaryChanged);
        if (await CutProblemAsync(revision.CompanyId, revision.EffectiveFrom, revision.CurrentSalary, revision.NewSalary, cancellationToken) is { } cut)
            return FieldFail<SalaryRevisionDto>("effectiveFrom", cut);

        // Months already paid at the old salary are owed the difference, paid by the next payroll.
        var arrears = await ArrearsAsync(revision, current, cancellationToken);
        var endedOn = current.EffectiveTo;
        current.EndAssignment(revision.EffectiveFrom.AddDays(-1));
        await _structures.AssignStructureAsync(EmployeeSalaryAssignment.Create(revision.EmployeeId, revision.NewStructureId ?? current.SalaryStructureId,
            revision.NewSalary, revision.EffectiveFrom, endedOn), cancellationToken);
        revision.Approve(caller.Name, Clean(request.Note), _clock.UtcNow);
        revision.AddArrears(arrears);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var employeeName = FullName(revision.Employee);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(revision.EmployeeId),
            NotificationTexts.SalaryRevised(revision.NewSalary, revision.EffectiveFrom), cancellationToken);
        if (revision.ProposedByEmployeeId is int proposer && proposer != revision.EmployeeId)
            await _notifier.NotifyAsync(NotificationRecipients.Employees(proposer),
                NotificationTexts.SalaryRevisionApproved(employeeName, revision.CurrentSalary, revision.NewSalary, revision.EffectiveFrom), cancellationToken);
        var owed = arrears.Sum(a => a.Amount);
        var months = SalaryRevisionRules.MonthsText(arrears.Select(a => (a.PeriodYear, a.PeriodMonth)));
        if (owed > 0)
            await _notifier.NotifyAsync(NotificationRecipients.Employees(revision.EmployeeId), NotificationTexts.SalaryArrears(owed, months), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<SalaryRevisionDto>.Success(await ToDtoAsync(revision, caller, cancellationToken), owed > 0
            ? string.Format(SalaryRevisionMessages.ApprovedWithArrearsFormat, CompanySettingCatalog.Amount(owed), months)
            : SalaryRevisionMessages.Approved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryRevisionDto>> Handle(RejectSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var (revision, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<SalaryRevisionDto>.Fail(error);
        if (!revision!.IsPending) return ApiResponse<SalaryRevisionDto>.Fail(SalaryRevisionMessages.NotPending);
        if (!caller!.CanReject(revision)) return ApiResponse<SalaryRevisionDto>.Fail(Refusal(revision, caller));

        var reason = request.Reason!.Trim();
        revision.Reject(caller.Name, reason, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (revision.ProposedByEmployeeId is int proposer)
        {
            await _notifier.NotifyAsync(NotificationRecipients.Employees(proposer),
                NotificationTexts.SalaryRevisionRejected(FullName(revision.Employee), reason), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return ApiResponse<SalaryRevisionDto>.Success(await ToDtoAsync(revision, caller, cancellationToken), SalaryRevisionMessages.Rejected);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<SalaryRevisionDto>> Handle(CancelSalaryRevisionCommand request, CancellationToken cancellationToken)
    {
        var (revision, caller, error) = await LoadAsync(request.Id, cancellationToken);
        if (error != null) return ApiResponse<SalaryRevisionDto>.Fail(error);
        if (!revision!.IsPending) return ApiResponse<SalaryRevisionDto>.Fail(SalaryRevisionMessages.NotPending);
        if (!caller!.CanCancel(revision)) return ApiResponse<SalaryRevisionDto>.Fail(SalaryRevisionMessages.OnlyProposer);

        revision.Cancel(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<SalaryRevisionDto>.Success(await ToDtoAsync(revision, caller, cancellationToken), SalaryRevisionMessages.Cancelled);
    }
    #endregion

    /// <summary>A revision of the active company the caller can see; another company's, or one hidden from the caller, is not found.</summary>
    private async Task<(SalaryRevision? Revision, Caller? Caller, string? Error)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return (null, null, SalaryRevisionMessages.NoCompany);
        var revision = await _revisions.GetInCompanyAsync(companyId.Value, await _ids.IdOrNoMatchAsync<SalaryRevision>(id, cancellationToken), cancellationToken);
        var caller = await CallerAsync(cancellationToken);
        return revision == null || !caller.CanSee(revision) ? (null, null, SalaryRevisionMessages.NotFound) : (revision, caller, null);
    }

    private static string Refusal(SalaryRevision r, Caller c) => c.IsOwn(r) ? SalaryRevisionMessages.NotYourOwn : SalaryRevisionMessages.CannotDecide;

    private static string? Clean(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    /// <summary>Tells whoever decides next: HR while it waits for HR, finance once it waits for finance.</summary>
    private async Task NotifyDeciders(SalaryRevision r, CancellationToken cancellationToken)
    {
        var permission = r.Status == SalaryRevisionStatus.PendingHr ? PolicyNames.Salary.Review : PolicyNames.Salary.Manage;
        await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(permission, r.CompanyId),
            NotificationTexts.SalaryRevisionToReview(FullName(r.Employee), r.CurrentSalary, r.NewSalary, r.EffectiveFrom), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
