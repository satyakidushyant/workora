using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance;

/// <summary>Review cycles (HR).</summary>
public class CycleHandlers :
    IRequestHandler<GetCyclesQuery, ApiResponse<IReadOnlyList<CycleDto>>>,
    IRequestHandler<GetCycleQuery, ApiResponse<CycleDetailDto>>,
    IRequestHandler<CreateCycleCommand, ApiResponse<CycleDetailDto>>,
    IRequestHandler<UpdateCycleCommand, ApiResponse<CycleDetailDto>>,
    IRequestHandler<AddParticipantsCommand, ApiResponse<CycleDetailDto>>,
    IRequestHandler<CloseCycleCommand, ApiResponse<CycleDetailDto>>
{
    private readonly IPerformanceRepository _repo;
    private readonly IEmployeeRepository _employees;
    private readonly IPerformanceActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public CycleHandlers(IPerformanceRepository repo, IEmployeeRepository employees, IPerformanceActorResolver actors,
        ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _employees = employees;
        _actors = actors;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private int CompanyId(int? requested = null) => _tenant.ResolveCompanyId(requested) ?? -1;

    private static ApiResponse<CycleDetailDto> NotFound() => ApiResponse<CycleDetailDto>.Fail(ResponseMessage.PerformanceCycleNotFound.GetDescription());

    private static ApiResponse<CycleDetailDto> FieldFail(string field, string message) =>
        ApiResponse<CycleDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<PerformanceCycle?> CycleAsync(int id, CancellationToken cancellationToken)
    {
        var cycle = await _repo.GetCycleAsync(id, cancellationToken);
        return cycle != null && cycle.CompanyId == CompanyId() ? cycle : null;
    }

    private async Task<CycleDetailDto> DetailAsync(PerformanceCycle cycle, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var appraisals = await _repo.GetCycleAppraisalsAsync(cycle.Id, cancellationToken);
        return new CycleDetailDto(CycleDto.From(cycle, await _repo.CountCycleAsync(cycle.Id, cancellationToken)),
            appraisals.Select(a => AppraisalDto.From(a, actor)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<CycleDto>>> Handle(GetCyclesQuery request, CancellationToken cancellationToken)
    {
        var cycles = await _repo.GetCyclesAsync(CompanyId(request.CompanyId), cancellationToken);
        return ApiResponse<IReadOnlyList<CycleDto>>.Success(cycles.Select(c => CycleDto.From(c.Cycle, c.Counts)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(GetCycleQuery request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        return cycle == null ? NotFound() : ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(CreateCycleCommand request, CancellationToken cancellationToken)
    {
        var companyId = CompanyId();
        if (await _repo.CycleNameExistsAsync(companyId, request.Name, null, cancellationToken))
            return FieldFail("name", "Another cycle already has this name.");
        var cycle = PerformanceCycle.Create(companyId, request.Name, request.PeriodStart, request.PeriodEnd, request.DueDate);
        await _repo.AddCycleAsync(cycle, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken), ResponseMessage.PerformanceCycleCreated.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(UpdateCycleCommand request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        if (cycle == null) return NotFound();
        if (!cycle.IsOpen) return ApiResponse<CycleDetailDto>.Fail("The cycle is closed.");
        if (await _repo.CycleNameExistsAsync(cycle.CompanyId, request.Name, cycle.Id, cancellationToken))
            return FieldFail("name", "Another cycle already has this name.");
        cycle.Edit(request.Name, request.PeriodStart, request.PeriodEnd, request.DueDate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken), ResponseMessage.PerformanceCycleUpdated.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(AddParticipantsCommand request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        if (cycle == null) return NotFound();
        if (!cycle.IsOpen) return ApiResponse<CycleDetailDto>.Fail("The cycle is closed.");

        var already = await _repo.GetCycleEmployeeIdsAsync(cycle.Id, cancellationToken);
        var eligible = await _repo.GetEligibleEmployeesAsync(cycle.CompanyId, cycle.PeriodEnd, cancellationToken);
        List<Employee> chosen;
        if (request.Everyone)
        {
            chosen = eligible.Where(e => !already.Contains(e.Id)).ToList();
        }
        else
        {
            var byId = eligible.ToDictionary(e => e.Id);
            var unknown = request.EmployeeIds.Distinct().Where(id => !byId.ContainsKey(id)).ToList();
            if (unknown.Count > 0)
                return FieldFail("employeeIds", "Choose current employees of this company who had joined by the end of the period.");
            chosen = request.EmployeeIds.Distinct().Where(id => !already.Contains(id)).Select(id => byId[id]).ToList();
        }
        if (chosen.Count == 0)
            return ApiResponse<CycleDetailDto>.Fail(request.Everyone ? "Everyone is already in this cycle." : "They are already in this cycle.");

        await _repo.AddAppraisalsAsync(chosen.Select(e => Appraisal.Create(cycle.CompanyId, cycle.Id, e.Id, e.ManagerId)), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken),
            chosen.Count == 1 ? "1 employee added to the cycle." : $"{chosen.Count} employees added to the cycle.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(CloseCycleCommand request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        if (cycle == null) return NotFound();
        if (!cycle.IsOpen) return ApiResponse<CycleDetailDto>.Fail("The cycle is already closed.");
        var counts = await _repo.CountCycleAsync(cycle.Id, cancellationToken);
        var unfinished = counts.Total - counts.Finalized;
        if (counts.Total == 0) return ApiResponse<CycleDetailDto>.Fail("Add employees before closing the cycle.");
        if (unfinished > 0)
            return ApiResponse<CycleDetailDto>.Fail(unfinished == 1 ? "1 review is not final yet." : $"{unfinished} reviews are not final yet.");
        cycle.Close(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken), ResponseMessage.PerformanceCycleClosed.GetDescription());
    }
}

/// <summary>Reviews.</summary>
public class AppraisalHandlers :
    IRequestHandler<GetAppraisalsQuery, ApiResponse<AppraisalPageDto>>,
    IRequestHandler<GetMyAppraisalsQuery, ApiResponse<IReadOnlyList<AppraisalDto>>>,
    IRequestHandler<GetAppraisalQuery, ApiResponse<AppraisalDto>>,
    IRequestHandler<RateAppraisalCommand, ApiResponse<AppraisalDto>>,
    IRequestHandler<MoveAppraisalCommand, ApiResponse<AppraisalDto>>,
    IRequestHandler<ChangeReviewerCommand, ApiResponse<AppraisalDto>>,
    IRequestHandler<RemoveAppraisalCommand, ApiResponse<bool>>
{
    private readonly IPerformanceRepository _repo;
    private readonly IEmployeeRepository _employees;
    private readonly IPerformanceActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AppraisalHandlers(IPerformanceRepository repo, IEmployeeRepository employees, IPerformanceActorResolver actors,
        ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _employees = employees;
        _actors = actors;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private static ApiResponse<AppraisalDto> NotFound() => ApiResponse<AppraisalDto>.Fail(ResponseMessage.AppraisalNotFound.GetDescription());

    private static ApiResponse<AppraisalDto> NotAllowed() => ApiResponse<AppraisalDto>.Fail(ResponseMessage.PerformanceActionNotAllowed.GetDescription());

    private async Task<(Appraisal? Appraisal, PerformanceActor Actor)> LoadAsync(int id, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var a = await _repo.GetAppraisalAsync(id, cancellationToken);
        return (a != null && actor.CanSee(a) ? a : null, actor);
    }

    private async Task<ApiResponse<AppraisalDto>> SavedAsync(Appraisal a, PerformanceActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var fresh = await _repo.GetAppraisalAsync(a.Id, cancellationToken);
        return ApiResponse<AppraisalDto>.Success(AppraisalDto.From(fresh!, actor), message);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AppraisalPageDto>> Handle(GetAppraisalsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var scope = new PerformanceScope(_tenant.ResolveCompanyId(request.CompanyId) ?? -1, actor.IsHr, actor.EmployeeId);
        var (items, total) = await _repo.GetAppraisalsPagedAsync(scope, request.CycleId, request.Status, request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<AppraisalPageDto>.Success(new AppraisalPageDto(items.Select(a => AppraisalDto.From(a, actor)).ToList(),
            total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<AppraisalDto>>> Handle(GetMyAppraisalsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        IReadOnlyList<Appraisal> items = actor.EmployeeId.HasValue
            ? await _repo.GetEmployeeAppraisalsAsync(actor.EmployeeId.Value, cancellationToken) : new List<Appraisal>();
        return ApiResponse<IReadOnlyList<AppraisalDto>>.Success(items.Select(a => AppraisalDto.From(a, actor)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AppraisalDto>> Handle(GetAppraisalQuery request, CancellationToken cancellationToken)
    {
        var (a, actor) = await LoadAsync(request.Id, cancellationToken);
        return a == null ? NotFound() : ApiResponse<AppraisalDto>.Success(AppraisalDto.From(a, actor));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AppraisalDto>> Handle(RateAppraisalCommand request, CancellationToken cancellationToken)
    {
        var (a, actor) = await LoadAsync(request.Id, cancellationToken);
        if (a == null) return NotFound();
        var can = actor.Actions(a);
        var now = _clock.UtcNow;
        switch (request.Step)
        {
            case AppraisalStep.SelfReview when can.SelfReview:
                a.SubmitSelfReview(request.Rating, request.Comments!, now);
                return await SavedAsync(a, actor, ResponseMessage.SelfReviewSubmitted.GetDescription(), cancellationToken);
            case AppraisalStep.ManagerReview when can.ManagerReview:
                a.SubmitManagerReview(request.Rating, request.Comments!, actor.Name, now);
                return await SavedAsync(a, actor, ResponseMessage.ManagerReviewSubmitted.GetDescription(), cancellationToken);
            case AppraisalStep.Finalize when can.Finalize:
                a.Finalize(request.Rating, request.Comments, actor.Name, now);
                return await SavedAsync(a, actor, ResponseMessage.AppraisalFinalized.GetDescription(), cancellationToken);
            default:
                return NotAllowed();
        }
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AppraisalDto>> Handle(MoveAppraisalCommand request, CancellationToken cancellationToken)
    {
        var (a, actor) = await LoadAsync(request.Id, cancellationToken);
        if (a == null) return NotFound();
        var can = actor.Actions(a);
        switch (request.Move)
        {
            case AppraisalMove.SkipSelfReview when can.SkipSelfReview:
                a.SkipSelfReview();
                return await SavedAsync(a, actor, ResponseMessage.SelfReviewSkipped.GetDescription(), cancellationToken);
            case AppraisalMove.ReturnToManager when can.ReturnToManager:
                a.ReturnToManager();
                return await SavedAsync(a, actor, ResponseMessage.AppraisalReturnedToManager.GetDescription(), cancellationToken);
            default:
                return NotAllowed();
        }
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AppraisalDto>> Handle(ChangeReviewerCommand request, CancellationToken cancellationToken)
    {
        var (a, actor) = await LoadAsync(request.Id, cancellationToken);
        if (a == null) return NotFound();
        if (!actor.Actions(a).ChangeReviewer) return NotAllowed();
        if (request.ReviewerEmployeeId.HasValue)
        {
            var reviewer = await _employees.GetByIdAsync(request.ReviewerEmployeeId.Value, cancellationToken);
            const string field = "reviewerEmployeeId";
            if (reviewer == null || reviewer.CompanyId != a.CompanyId)
                return ApiResponse<AppraisalDto>.Fail("Choose an employee of this company.", new List<FieldError> { new(field, "Choose an employee of this company.") });
            if (reviewer.Id == a.EmployeeId)
                return ApiResponse<AppraisalDto>.Fail("Nobody reviews themselves.", new List<FieldError> { new(field, "Nobody reviews themselves.") });
            if (reviewer.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
                return ApiResponse<AppraisalDto>.Fail("That employee has left.", new List<FieldError> { new(field, "That employee has left.") });
        }
        a.ChangeReviewer(request.ReviewerEmployeeId);
        return await SavedAsync(a, actor, ResponseMessage.AppraisalReviewerChanged.GetDescription(), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(RemoveAppraisalCommand request, CancellationToken cancellationToken)
    {
        var (a, actor) = await LoadAsync(request.Id, cancellationToken);
        if (a == null) return ApiResponse<bool>.Fail(ResponseMessage.AppraisalNotFound.GetDescription());
        if (!actor.Actions(a).Remove) return ApiResponse<bool>.Fail(ResponseMessage.PerformanceActionNotAllowed.GetDescription());
        _repo.Remove(a);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ResponseMessage.AppraisalRemoved.GetDescription());
    }
}

/// <summary>Goals.</summary>
public class GoalHandlers :
    IRequestHandler<GetMyGoalsQuery, ApiResponse<IReadOnlyList<GoalDto>>>,
    IRequestHandler<GetGoalsQuery, ApiResponse<GoalPageDto>>,
    IRequestHandler<CreateGoalCommand, ApiResponse<GoalDto>>,
    IRequestHandler<UpdateGoalCommand, ApiResponse<GoalDto>>,
    IRequestHandler<UpdateGoalProgressCommand, ApiResponse<GoalDto>>,
    IRequestHandler<CancelGoalCommand, ApiResponse<GoalDto>>
{
    private readonly IPerformanceRepository _repo;
    private readonly IEmployeeRepository _employees;
    private readonly IPerformanceActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GoalHandlers(IPerformanceRepository repo, IEmployeeRepository employees, IPerformanceActorResolver actors,
        ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _employees = employees;
        _actors = actors;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<GoalDto> NotFound() => ApiResponse<GoalDto>.Fail(ResponseMessage.GoalNotFound.GetDescription());

    private static ApiResponse<GoalDto> FieldFail(string field, string message) =>
        ApiResponse<GoalDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<(Goal? Goal, PerformanceActor Actor)> LoadAsync(int id, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var g = await _repo.GetGoalAsync(id, cancellationToken);
        return (g != null && actor.CanSee(g) ? g : null, actor);
    }

    private async Task<ApiResponse<GoalDto>> SavedAsync(Goal g, PerformanceActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var fresh = await _repo.GetGoalAsync(g.Id, cancellationToken);
        return ApiResponse<GoalDto>.Success(GoalDto.From(fresh!, actor, Today), message);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<GoalDto>>> Handle(GetMyGoalsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        IReadOnlyList<Goal> items = actor.EmployeeId.HasValue ? await _repo.GetEmployeeGoalsAsync(actor.EmployeeId.Value, cancellationToken) : new List<Goal>();
        return ApiResponse<IReadOnlyList<GoalDto>>.Success(items.Select(g => GoalDto.From(g, actor, Today)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalPageDto>> Handle(GetGoalsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var scope = new PerformanceScope(_tenant.ResolveCompanyId(request.CompanyId) ?? -1, actor.IsHr, actor.EmployeeId);
        var (items, total) = await _repo.GetGoalsPagedAsync(scope, request.EmployeeId, request.Status, request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<GoalPageDto>.Success(new GoalPageDto(items.Select(g => GoalDto.From(g, actor, Today)).ToList(),
            total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(CreateGoalCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (request.TargetDate < Today) return FieldFail("targetDate", "The target date cannot be in the past.");
        var id = request.EmployeeId ?? actor.EmployeeId;
        if (id == null) return FieldFail("employeeId", "Choose whose goal it is.");
        var employee = await _employees.GetByIdAsync(id.Value, cancellationToken);
        if (employee == null || employee.CompanyId != (_tenant.ResolveCompanyId() ?? -1))
            return FieldFail("employeeId", "Choose an employee of this company.");
        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
            return FieldFail("employeeId", "That employee has left.");
        if (!actor.MaySetGoalFor(employee))
            return FieldFail("employeeId", "You can set goals only for yourself or the people who report to you.");

        var goal = Goal.Create(employee.CompanyId, employee.Id, request.Title, request.Description, request.TargetDate, actor.Name);
        await _repo.AddGoalAsync(goal, cancellationToken);
        return await SavedAsync(goal, actor, ResponseMessage.GoalCreated.GetDescription(), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(UpdateGoalCommand request, CancellationToken cancellationToken)
    {
        var (g, actor) = await LoadAsync(request.Id, cancellationToken);
        if (g == null) return NotFound();
        if (!actor.Actions(g).Edit) return ApiResponse<GoalDto>.Fail(ResponseMessage.PerformanceActionNotAllowed.GetDescription());
        if (request.TargetDate != g.TargetDate && request.TargetDate < Today)
            return FieldFail("targetDate", "The target date cannot be in the past.");
        g.Edit(request.Title, request.Description, request.TargetDate);
        return await SavedAsync(g, actor, ResponseMessage.GoalUpdated.GetDescription(), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(UpdateGoalProgressCommand request, CancellationToken cancellationToken)
    {
        var (g, actor) = await LoadAsync(request.Id, cancellationToken);
        if (g == null) return NotFound();
        if (!actor.Actions(g).Progress) return ApiResponse<GoalDto>.Fail(ResponseMessage.PerformanceActionNotAllowed.GetDescription());
        g.UpdateProgress(request.Progress, request.Note, _clock.UtcNow);
        return await SavedAsync(g, actor, ResponseMessage.GoalProgressUpdated.GetDescription(), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(CancelGoalCommand request, CancellationToken cancellationToken)
    {
        var (g, actor) = await LoadAsync(request.Id, cancellationToken);
        if (g == null) return NotFound();
        if (!actor.Actions(g).Cancel) return ApiResponse<GoalDto>.Fail(ResponseMessage.PerformanceActionNotAllowed.GetDescription());
        g.Cancel();
        return await SavedAsync(g, actor, ResponseMessage.GoalCancelled.GetDescription(), cancellationToken);
    }
}
