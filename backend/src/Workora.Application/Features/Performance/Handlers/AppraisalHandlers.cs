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
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AppraisalHandlers(IPerformanceRepository repo, IEmployeeRepository employees, IPerformanceActorResolver actors,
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

    private static ApiResponse<AppraisalDto> NotFound() => ApiResponse<AppraisalDto>.Fail(PerformanceMessages.AppraisalNotFound);

    private static ApiResponse<AppraisalDto> NotAllowed() => ApiResponse<AppraisalDto>.Fail(PerformanceMessages.ActionNotAllowed);

    private async Task<(Appraisal? Appraisal, PerformanceActor Actor)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var a = await _repo.GetAppraisalAsync(await _ids.IdOrNoMatchAsync<Appraisal>(id, cancellationToken), cancellationToken);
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
        var scope = new PerformanceScope(await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1, actor.IsHr, actor.EmployeeId);
        var (items, total) = await _repo.GetAppraisalsPagedAsync(scope, await _ids.FilterIdAsync<PerformanceCycle>(request.CycleId, cancellationToken), request.Status, request.SearchTerm,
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
                return await SavedAsync(a, actor, PerformanceMessages.SelfReviewSubmitted, cancellationToken);
            case AppraisalStep.ManagerReview when can.ManagerReview:
                a.SubmitManagerReview(request.Rating, request.Comments!, actor.Name, now);
                return await SavedAsync(a, actor, PerformanceMessages.ManagerReviewSubmitted, cancellationToken);
            case AppraisalStep.Finalize when can.Finalize:
                a.Finalize(request.Rating, request.Comments, actor.Name, now);
                return await SavedAsync(a, actor, PerformanceMessages.AppraisalFinalized, cancellationToken);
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
                return await SavedAsync(a, actor, PerformanceMessages.SelfReviewSkipped, cancellationToken);
            case AppraisalMove.ReturnToManager when can.ReturnToManager:
                a.ReturnToManager();
                return await SavedAsync(a, actor, PerformanceMessages.AppraisalReturnedToManager, cancellationToken);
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
        Employee? reviewer = null;
        if (request.ReviewerEmployeeId.HasValue)
        {
            reviewer = await _employees.GetByUuidAsync(request.ReviewerEmployeeId.Value, cancellationToken);
            const string field = "reviewerEmployeeId";
            if (reviewer == null || reviewer.CompanyId != a.CompanyId)
                return ApiResponse<AppraisalDto>.Fail(PerformanceMessages.ChooseEmployeeOfThisCompany, new List<FieldError> { new(field, PerformanceMessages.ChooseEmployeeOfThisCompany) });
            if (reviewer.Id == a.EmployeeId)
                return ApiResponse<AppraisalDto>.Fail(PerformanceMessages.NobodyReviewsThemselves, new List<FieldError> { new(field, PerformanceMessages.NobodyReviewsThemselves) });
            if (reviewer.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
                return ApiResponse<AppraisalDto>.Fail(PerformanceMessages.ThatEmployeeHasLeft, new List<FieldError> { new(field, PerformanceMessages.ThatEmployeeHasLeft) });
        }
        a.ChangeReviewer(reviewer?.Id);
        return await SavedAsync(a, actor, PerformanceMessages.AppraisalReviewerChanged, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(RemoveAppraisalCommand request, CancellationToken cancellationToken)
    {
        var (a, actor) = await LoadAsync(request.Id, cancellationToken);
        if (a == null) return ApiResponse<bool>.Fail(PerformanceMessages.AppraisalNotFound);
        if (!actor.Actions(a).Remove) return ApiResponse<bool>.Fail(PerformanceMessages.ActionNotAllowed);
        _repo.Remove(a);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, PerformanceMessages.AppraisalRemoved);
    }
}
