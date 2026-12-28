using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.CompanyMoves.Commands;
using Workora.Application.Features.CompanyMoves.Common;
using Workora.Application.Features.CompanyMoves.DTOs;
using Workora.Application.Features.CompanyMoves.Queries;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.CompanyMoves.Handlers;

/// <summary>
/// Moving a person to another company of the tenant is an exit and a rehire (FR-16.4): the record in the active company ends the day before
/// the move and a new record, with a new employee code, starts in the other company on the move date, linked to the old one. The person's
/// sign-in, bank accounts, emergency contacts, PAN, UAN and ESIC number follow them; leave balances, salary and payroll start afresh.
/// Open loans (FR-25.6), assets still out, an exit or a salary revision in progress and direct reports stop the move.
/// </summary>
public class CompanyMoveHandlers :
    IRequestHandler<GetCompanyMoveOptionsQuery, ApiResponse<CompanyMoveOptionsDto>>,
    IRequestHandler<GetEmployeeRecordsQuery, ApiResponse<IReadOnlyList<EmployeeRecordDto>>>,
    IRequestHandler<MoveEmployeeToCompanyCommand, ApiResponse<CompanyMoveResultDto>>
{
    private readonly ICompanyMoveRepository _moves;
    private readonly ISalaryStructureRepository _structures;
    private readonly IUserRepository _users;
    private readonly IUserCompanyAccessRepository _access;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public CompanyMoveHandlers(ICompanyMoveRepository moves, ISalaryStructureRepository structures, IUserRepository users,
        IUserCompanyAccessRepository access, ITenantSnapshotProvider snapshots, ISelfServiceEmployeeResolver self, ITenantContext tenant,
        IDateTimeProvider clock, INotifier notifier, IUnitOfWork unitOfWork,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _moves = moves;
        _structures = structures;
        _users = users;
        _access = access;
        _snapshots = snapshots;
        _self = self;
        _tenant = tenant;
        _clock = clock;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);

    private static string FullName(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static bool HasLeft(Employee e) => e.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated;

    /// <summary>The employee of the active company, or why not.</summary>
    private async Task<(Employee? Employee, string? Error)> LoadAsync(Guid employeeUuid, CancellationToken cancellationToken)
    {
        var companyId = ActiveCompanyId();
        if (companyId == null) return (null, CompanyMoveMessages.NoCompany);
        var employee = await _moves.GetEmployeeAsync(await _ids.IdOrNoMatchAsync<Employee>(employeeUuid, cancellationToken), cancellationToken);
        if (employee == null) return (null, CompanyMoveMessages.EmployeeNotFound);
        if (employee.CompanyId != companyId) return (null, CompanyMoveMessages.NotInActiveCompany);
        return (employee, null);
    }

    /// <summary>What stops the move: having left, open loans, assets out, an exit or revision in progress, direct reports, or moving oneself.</summary>
    private async Task<List<string>> BlockersAsync(Employee e, CancellationToken cancellationToken)
    {
        var list = new List<string>();
        if (HasLeft(e)) { list.Add(string.Format(CompanyMoveMessages.AlreadyLeftFormat, FullName(e))); return list; }
        var (me, _) = await _self.ResolveAsync(cancellationToken);
        if (me?.Id == e.Id) list.Add(CompanyMoveMessages.NotOwn);
        var loans = await _moves.CountOpenLoansAsync(e.Id, cancellationToken);
        if (loans > 0) list.Add(string.Format(CompanyMoveMessages.OpenLoansFormat, loans));
        var assets = await _moves.CountAssetsOutAsync(e.Id, cancellationToken);
        if (assets > 0) list.Add(string.Format(CompanyMoveMessages.AssetsOutFormat, assets));
        if (await _moves.HasOpenExitAsync(e.Id, cancellationToken)) list.Add(CompanyMoveMessages.OpenExit);
        if (await _moves.HasOpenRevisionAsync(e.Id, cancellationToken)) list.Add(CompanyMoveMessages.OpenRevision);
        var reports = await _moves.CountDirectReportsAsync(e.Id, cancellationToken);
        if (reports > 0) list.Add(string.Format(CompanyMoveMessages.DirectReportsFormat, reports));
        return list;
    }

    private IReadOnlyList<int> OtherCompanies(int here) => _tenant.AllowedCompanyIds.Where(id => id != here).ToList();

    #region Queries
    /// <inheritdoc />
    public async Task<ApiResponse<CompanyMoveOptionsDto>> Handle(GetCompanyMoveOptionsQuery request, CancellationToken cancellationToken)
    {
        var (e, error) = await LoadAsync(request.EmployeeId, cancellationToken);
        if (error != null) return ApiResponse<CompanyMoveOptionsDto>.Fail(error);
        var others = OtherCompanies(e!.CompanyId);
        var blockers = await BlockersAsync(e, cancellationToken);
        if (others.Count == 0) blockers.Add(CompanyMoveMessages.NoOtherCompany);

        var companies = await _moves.GetCompaniesAsync(others, cancellationToken);
        var ids = companies.Select(c => c.Id).ToList();
        var departments = await _moves.GetDepartmentsAsync(ids, cancellationToken);
        var designations = await _moves.GetDesignationsAsync(departments.Select(d => d.Id).ToList(), cancellationToken);
        var branches = await _moves.GetBranchesAsync(ids, cancellationToken);
        var people = await _moves.GetCurrentEmployeesAsync(ids, cancellationToken);
        var structures = await _moves.GetStructuresAsync(ids, cancellationToken);
        var paid = await _moves.GetLastPaidPeriodsAsync(ids.Append(e.CompanyId).ToList(), cancellationToken);
        int? Paid(int id) => paid.TryGetValue(id, out var p) ? p : null;

        var targets = companies.Select(c =>
        {
            var deps = departments.Where(d => d.CompanyId == c.Id).ToList();
            var depIds = deps.ToDictionary(d => d.Id, d => d.Uuid);
            return new MoveTargetDto(c.Uuid, c.Name, c.Code, Paid(c.Id) is int p ? CompanyMoveRules.MonthName(p) : null,
                CompanyMoveRules.EarliestDate(e.HireDate, Today, Paid(e.CompanyId), Paid(c.Id)),
                deps.Select(d => new MoveRefDto(d.Uuid, d.Name)).ToList(),
                designations.Where(d => depIds.ContainsKey(d.DepartmentId)).Select(d => new MoveDesignationDto(d.Uuid, d.Title, depIds[d.DepartmentId])).ToList(),
                branches.Where(b => b.CompanyId == c.Id).Select(b => new MoveRefDto(b.Uuid, b.Name)).ToList(),
                people.Where(p => p.CompanyId == c.Id).Select(p => new MoveRefDto(p.Uuid, $"{FullName(p)} ({p.EmployeeCode})")).ToList(),
                structures.Where(s => s.CompanyId == c.Id).Select(s => new MoveRefDto(s.Uuid, s.Name)).ToList());
        }).ToList();

        return ApiResponse<CompanyMoveOptionsDto>.Success(new CompanyMoveOptionsDto(e.Uuid, FullName(e), e.Company.Name, e.HireDate, blockers,
            Today.AddDays(CompanyMoveLimits.MaxDaysAhead), targets), CompanyMoveMessages.Retrieved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EmployeeRecordDto>>> Handle(GetEmployeeRecordsQuery request, CancellationToken cancellationToken)
    {
        var start = await _moves.GetRecordAsync(await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId, cancellationToken), cancellationToken);
        if (start == null) return ApiResponse<IReadOnlyList<EmployeeRecordDto>>.Fail(CompanyMoveMessages.EmployeeNotFound);

        var chain = new List<Employee> { start };
        var back = start;
        while (back.PreviousEmployeeId is int prev && chain.Count < CompanyMoveLimits.MaxRecords
               && await _moves.GetRecordAsync(prev, cancellationToken) is { } older)
        {
            chain.Insert(0, older);
            back = older;
        }
        var forward = start;
        while (chain.Count < CompanyMoveLimits.MaxRecords && await _moves.GetNextRecordAsync(forward.Id, cancellationToken) is { } newer)
        {
            chain.Add(newer);
            forward = newer;
        }

        var list = chain.Select(r => new EmployeeRecordDto(r.Uuid, r.EmployeeCode, r.Company.Uuid, r.Company.Name, r.HireDate,
            HasLeft(r) ? r.TerminationDate : null, r.EmploymentStatus, r.Id == start.Id)).ToList();
        return ApiResponse<IReadOnlyList<EmployeeRecordDto>>.Success(list, CompanyMoveMessages.RecordsRetrieved);
    }
    #endregion

    #region Move
    /// <inheritdoc />
    public async Task<ApiResponse<CompanyMoveResultDto>> Handle(MoveEmployeeToCompanyCommand request, CancellationToken cancellationToken)
    {
        var (old, error) = await LoadAsync(request.EmployeeId, cancellationToken);
        if (error != null) return ApiResponse<CompanyMoveResultDto>.Fail(error);
        var blockers = await BlockersAsync(old!, cancellationToken);
        if (blockers.Count > 0) return ApiResponse<CompanyMoveResultDto>.Fail(blockers[0]);

        var targetCompanyId = await _ids.FindIdAsync<Company>(request.TargetCompanyId, cancellationToken);
        if (targetCompanyId is not int targetId || !OtherCompanies(old!.CompanyId).Contains(targetId))
            return FieldFail<CompanyMoveResultDto>(nameof(request.TargetCompanyId), CompanyMoveMessages.CompanyNotAllowed);
        var target = (await _moves.GetCompaniesAsync(new[] { targetId }, cancellationToken)).SingleOrDefault();
        if (target == null) return FieldFail<CompanyMoveResultDto>(nameof(request.TargetCompanyId), CompanyMoveMessages.CompanyNotAllowed);

        var there = new[] { target.Id };
        var department = (await _moves.GetDepartmentsAsync(there, cancellationToken)).FirstOrDefault(d => d.Uuid == request.DepartmentId);
        if (department == null) return FieldFail<CompanyMoveResultDto>(nameof(request.DepartmentId), CompanyMoveMessages.DepartmentNotThere);
        var designation = (await _moves.GetDesignationsAsync(new[] { department.Id }, cancellationToken)).FirstOrDefault(d => d.Uuid == request.DesignationId);
        if (designation == null) return FieldFail<CompanyMoveResultDto>(nameof(request.DesignationId), CompanyMoveMessages.DesignationNotThere);
        var branch = (await _moves.GetBranchesAsync(there, cancellationToken)).FirstOrDefault(b => b.Uuid == request.BranchId);
        if (branch == null)
            return FieldFail<CompanyMoveResultDto>(nameof(request.BranchId), CompanyMoveMessages.BranchNotThere);
        var manager = request.ManagerId is { } managerUuid
            ? (await _moves.GetCurrentEmployeesAsync(there, cancellationToken)).FirstOrDefault(p => p.Uuid == managerUuid)
            : null;
        if (request.ManagerId != null && manager == null)
            return FieldFail<CompanyMoveResultDto>("managerId", CompanyMoveMessages.ManagerNotThere);
        var structure = request.SalaryStructureId is { } structureUuid
            ? (await _moves.GetStructuresAsync(there, cancellationToken)).FirstOrDefault(s => s.Uuid == structureUuid)
            : null;
        if (request.SalaryStructureId != null && structure == null)
            return FieldFail<CompanyMoveResultDto>("salaryStructureId", CompanyMoveMessages.StructureNotThere);

        var paid = await _moves.GetLastPaidPeriodsAsync(new[] { old.CompanyId, target.Id }, cancellationToken);
        var problem = CompanyMoveRules.DateProblem(request.MoveDate, old.HireDate, Today,
            paid.TryGetValue(old.CompanyId, out var ph) ? ph : null, old.Company.Name, paid.TryGetValue(target.Id, out var pt) ? pt : null, target.Name);
        if (problem != null) return FieldFail<CompanyMoveResultDto>("moveDate", problem);

        // End the old record first: the person's email, national ID and sign-in are free for the new one only once it has left.
        var reason = request.Reason!.Trim();
        var userId = old.UserId;
        await _unitOfWork.EnsureTransactionAsync(cancellationToken);
        old.MoveOut(request.MoveDate.AddDays(-1), string.Format(CompanyMoveMessages.MovedReasonFormat, target.Name, reason));
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var code = await _moves.NextEmployeeCodeAsync(target.Id, request.MoveDate.Year, cancellationToken);
        var moved = Employee.Create(target.Id, code, old.FirstName, old.LastName, old.Email, old.Phone, old.NationalId, old.DateOfBirth, old.Gender,
            old.MaritalStatus, request.MoveDate, department.Id, designation.Id, branch.Id, manager?.Id, userId,
            EmploymentStatus.Active, old.EmploymentType, old.Address);
        moved.ContinueFrom(old, request.MoveDate, string.Format(CompanyMoveMessages.MovedInNotesFormat, old.Company.Name, old.EmployeeCode, reason));
        await _moves.AddEmployeeAsync(moved, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _moves.CopyContactsAsync(old, moved.Id, cancellationToken);
        if (structure != null && request.BaseSalary is decimal basic)
            await _structures.AssignStructureAsync(EmployeeSalaryAssignment.Create(moved.Id, structure.Id, basic, request.MoveDate), cancellationToken);

        // The sign-in can now use the new company, and opens in it.
        if (userId is int uid && await _users.GetByIdAsync(uid, cancellationToken) is { } user)
        {
            var companies = (await _access.GetByUserAsync(uid, cancellationToken)).Select(a => a.CompanyId).Append(target.Id).Distinct().ToList();
            await _access.ReplaceAsync(uid, companies, target.Id, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _snapshots.InvalidateUserAccessAsync(user.Uuid, cancellationToken);
        }

        await _notifier.NotifyAsync(NotificationRecipients.Employees(moved.Id), NotificationTexts.CompanyMoved(target.Name, request.MoveDate), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<CompanyMoveResultDto>.Success(
            new CompanyMoveResultDto(old.Uuid, moved.Uuid, moved.EmployeeCode, target.Uuid, target.Name, request.MoveDate),
            string.Format(CompanyMoveMessages.Moved, FullName(old), target.Name, moved.EmployeeCode));
    }
    #endregion
}
