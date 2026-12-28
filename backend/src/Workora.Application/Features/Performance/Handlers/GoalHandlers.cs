using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Performance.Commands;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Performance.DTOs;
using Workora.Application.Features.Performance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Handlers;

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
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GoalHandlers(IPerformanceRepository repo, IEmployeeRepository employees, IPerformanceActorResolver actors,
        ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _repo = repo;
        _employees = employees;
        _actors = actors;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<GoalDto> NotFound() => ApiResponse<GoalDto>.Fail(PerformanceMessages.GoalNotFound);

    private static ApiResponse<GoalDto> FieldFail(string field, string message) =>
        ApiResponse<GoalDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<(Goal? Goal, PerformanceActor Actor)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var g = await _repo.GetGoalAsync(await _ids.IdOrNoMatchAsync<Goal>(id, cancellationToken), cancellationToken);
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
        var scope = new PerformanceScope(await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1, actor.IsHr, actor.EmployeeId);
        var (items, total) = await _repo.GetGoalsPagedAsync(scope, await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken), request.Status, request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<GoalPageDto>.Success(new GoalPageDto(items.Select(g => GoalDto.From(g, actor, Today)).ToList(),
            total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(CreateGoalCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (request.TargetDate < Today) return FieldFail("targetDate", PerformanceMessages.TargetDateCannotBeInPast);
        var id = await _ids.FilterIdAsync<Employee>(request.EmployeeId, cancellationToken) ?? actor.EmployeeId;
        if (id == null) return FieldFail("employeeId", PerformanceMessages.ChooseWhoseGoalItIs);
        var employee = await _employees.GetByIdAsync(id.Value, cancellationToken);
        if (employee == null || employee.CompanyId != (_tenant.ResolveCompanyId() ?? -1))
            return FieldFail("employeeId", PerformanceMessages.ChooseEmployeeOfThisCompany);
        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
            return FieldFail("employeeId", PerformanceMessages.ThatEmployeeHasLeft);
        if (!actor.MaySetGoalFor(employee))
            return FieldFail("employeeId", PerformanceMessages.YouCanSetGoalsOnlyFor);

        var goal = Goal.Create(employee.CompanyId, employee.Id, request.Title, request.Description, request.TargetDate, actor.Name);
        await _repo.AddGoalAsync(goal, cancellationToken);
        return await SavedAsync(goal, actor, PerformanceMessages.GoalCreated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(UpdateGoalCommand request, CancellationToken cancellationToken)
    {
        var (g, actor) = await LoadAsync(request.Id, cancellationToken);
        if (g == null) return NotFound();
        if (!actor.Actions(g).Edit) return ApiResponse<GoalDto>.Fail(PerformanceMessages.ActionNotAllowed);
        if (request.TargetDate != g.TargetDate && request.TargetDate < Today)
            return FieldFail("targetDate", PerformanceMessages.TargetDateCannotBeInPast);
        g.Edit(request.Title, request.Description, request.TargetDate);
        return await SavedAsync(g, actor, PerformanceMessages.GoalUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(UpdateGoalProgressCommand request, CancellationToken cancellationToken)
    {
        var (g, actor) = await LoadAsync(request.Id, cancellationToken);
        if (g == null) return NotFound();
        if (!actor.Actions(g).Progress) return ApiResponse<GoalDto>.Fail(PerformanceMessages.ActionNotAllowed);
        g.UpdateProgress(request.Progress, request.Note, _clock.UtcNow);
        return await SavedAsync(g, actor, PerformanceMessages.GoalProgressUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GoalDto>> Handle(CancelGoalCommand request, CancellationToken cancellationToken)
    {
        var (g, actor) = await LoadAsync(request.Id, cancellationToken);
        if (g == null) return NotFound();
        if (!actor.Actions(g).Cancel) return ApiResponse<GoalDto>.Fail(PerformanceMessages.ActionNotAllowed);
        g.Cancel();
        return await SavedAsync(g, actor, PerformanceMessages.GoalCancelled, cancellationToken);
    }
}
