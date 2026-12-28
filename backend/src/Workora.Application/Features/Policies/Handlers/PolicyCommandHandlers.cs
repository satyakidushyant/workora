using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Policies.Commands;
using Workora.Application.Features.Policies.Common;
using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Handlers;

/// <summary>Handler for drafting, publishing, archiving and acknowledging policies.</summary>
public class PolicyCommandHandlers :
    IRequestHandler<CreatePolicyCommand, ApiResponse<PolicyDetailDto>>,
    IRequestHandler<UpdatePolicyCommand, ApiResponse<PolicyDetailDto>>,
    IRequestHandler<SavePolicyDraftCommand, ApiResponse<PolicyDetailDto>>,
    IRequestHandler<StartPolicyVersionCommand, ApiResponse<PolicyDetailDto>>,
    IRequestHandler<SetPolicyDraftFileCommand, ApiResponse<PolicyDetailDto>>,
    IRequestHandler<MovePolicyCommand, ApiResponse<PolicyDetailDto>>,
    IRequestHandler<DeletePolicyCommand, ApiResponse<bool>>,
    IRequestHandler<AcknowledgePolicyCommand, ApiResponse<PolicyDetailDto>>
{
    private readonly IPolicyRepository _policies;
    private readonly IPolicyActorResolver _actors;
    private readonly IPolicyViewBuilder _views;
    private readonly IFileStorageService _storage;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public PolicyCommandHandlers(IPolicyRepository policies, IPolicyActorResolver actors, IPolicyViewBuilder views, IFileStorageService storage,
        IDateTimeProvider clock, IUnitOfWork unitOfWork, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _policies = policies;
        _actors = actors;
        _views = views;
        _storage = storage;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<PolicyDetailDto> NotFound() => ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.NotFound);

    private static ApiResponse<PolicyDetailDto> NotAllowed() => ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.ActionNotAllowed);

    private async Task<ApiResponse<PolicyDetailDto>> SavedAsync(Policy policy, PolicyActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _policies.GetDetailAsync(policy.Id, cancellationToken);
        return ApiResponse<PolicyDetailDto>.Success(await _views.DetailAsync(saved!, actor, cancellationToken), message);
    }

    private async Task<(Policy? Policy, PolicyActor Actor)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var policy = await _policies.GetDetailAsync(await _ids.IdOrNoMatchAsync<Policy>(id, cancellationToken), cancellationToken);
        return (policy != null && actor.CanSee(policy) ? policy : null, actor);
    }

    /// <summary>Loads the policy, checks the action is allowed and runs the change; a domain refusal becomes a failed response.</summary>
    private async Task<ApiResponse<PolicyDetailDto>> ChangeAsync(Guid id, Func<PolicyActionsDto, bool> allowed, Action<Policy, PolicyActor> change,
        string message, CancellationToken cancellationToken)
    {
        var (policy, actor) = await LoadAsync(id, cancellationToken);
        if (policy == null) return NotFound();
        if (!allowed(actor.Actions(policy, acknowledgedCurrent: true))) return NotAllowed();
        try
        {
            change(policy, actor);
        }
        catch (DomainException e)
        {
            return ApiResponse<PolicyDetailDto>.Fail(e.Message);
        }
        return await SavedAsync(policy, actor, message, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyDetailDto>> Handle(CreatePolicyCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.CanManage || companyId == null) return NotAllowed();
        Policy policy;
        try
        {
            policy = Policy.Create(companyId.Value, request.Title, request.Category, request.Summary, request.RequiresAcknowledgment, request.Content,
                request.EffectiveDate ?? Today);
        }
        catch (DomainException e)
        {
            return ApiResponse<PolicyDetailDto>.Fail(e.Message);
        }
        await _policies.AddAsync(policy, cancellationToken);
        return await SavedAsync(policy, actor, PolicyMessages.Created, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ApiResponse<PolicyDetailDto>> Handle(UpdatePolicyCommand request, CancellationToken cancellationToken) =>
        ChangeAsync(request.Id, a => a.Edit,
            (p, _) => p.Update(request.Title, request.Category, request.Summary, request.RequiresAcknowledgment),
            PolicyMessages.Saved, cancellationToken);

    /// <inheritdoc />
    public Task<ApiResponse<PolicyDetailDto>> Handle(SavePolicyDraftCommand request, CancellationToken cancellationToken) =>
        ChangeAsync(request.Id, a => a.EditDraft,
            (p, _) => p.SaveDraft(request.Content, request.ChangeNote, request.EffectiveDate ?? Today),
            PolicyMessages.DraftSaved, cancellationToken);

    /// <inheritdoc />
    public Task<ApiResponse<PolicyDetailDto>> Handle(StartPolicyVersionCommand request, CancellationToken cancellationToken) =>
        ChangeAsync(request.Id, a => a.NewVersion, (p, _) => p.StartNewVersion(Today), PolicyMessages.NewVersionStarted, cancellationToken);

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyDetailDto>> Handle(SetPolicyDraftFileCommand request, CancellationToken cancellationToken)
    {
        var (policy, actor) = await LoadAsync(request.Id, cancellationToken);
        if (policy == null) return NotFound();
        if (!actor.Actions(policy, acknowledgedCurrent: true).EditDraft) return NotAllowed();
        if (request.Remove)
        {
            // The file stays in storage: an earlier published version may still use it.
            policy.RemoveDraftFile();
            return await SavedAsync(policy, actor, PolicyMessages.FileRemoved, cancellationToken);
        }

        var file = request.File!;
        var contentType = PolicyLimits.FileTypes[Path.GetExtension(file.FileName).ToLowerInvariant()];
        var key = await _storage.UploadAsync(file.Content, file.FileName, PolicyLimits.StorageModule, cancellationToken);
        policy.AttachDraftFile(key, Path.GetFileName(file.FileName), contentType, file.Length);
        return await SavedAsync(policy, actor, PolicyMessages.FileAttached, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ApiResponse<PolicyDetailDto>> Handle(MovePolicyCommand request, CancellationToken cancellationToken) => request.Move switch
    {
        PolicyMove.Publish => ChangeAsync(request.Id, a => a.Publish, (p, actor) => p.Publish(actor.Name, _clock.UtcNow), PolicyMessages.Published, cancellationToken),
        PolicyMove.Archive => ChangeAsync(request.Id, a => a.Archive, (p, _) => p.Archive(), PolicyMessages.Archived, cancellationToken),
        PolicyMove.Restore => ChangeAsync(request.Id, a => a.Restore, (p, _) => p.Restore(), PolicyMessages.Restored, cancellationToken),
        PolicyMove.DiscardDraft => ChangeAsync(request.Id, a => a.DiscardDraft, (p, _) => p.DiscardDraft(), PolicyMessages.DraftDiscarded, cancellationToken),
        _ => Task.FromResult(NotAllowed()),
    };

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeletePolicyCommand request, CancellationToken cancellationToken)
    {
        var (policy, actor) = await LoadAsync(request.Id, cancellationToken);
        if (policy == null) return ApiResponse<bool>.Fail(PolicyMessages.NotFound);
        if (!actor.Actions(policy, acknowledgedCurrent: true).Delete) return ApiResponse<bool>.Fail(PolicyMessages.OnlyNeverPublishedDeleted);
        policy.Delete(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, PolicyMessages.Deleted);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyDetailDto>> Handle(AcknowledgePolicyCommand request, CancellationToken cancellationToken)
    {
        var (policy, actor) = await LoadAsync(request.Id, cancellationToken);
        if (policy == null) return NotFound();
        if (!actor.EmployeeId.HasValue) return ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.NotLinked);
        if (policy.Status != PolicyStatus.Published) return ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.NotPublished);
        if (!policy.RequiresAcknowledgment) return ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.NoAcknowledgmentNeeded);
        // The employee acknowledges what they read: refused when a newer version came out meanwhile.
        if (policy.CurrentVersionNumber != request.VersionNumber) return ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.NewerVersion);
        if (await _policies.HasAcknowledgedAsync(policy.Current!.Id, actor.EmployeeId.Value, cancellationToken))
        {
            return ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.AlreadyAcknowledged);
        }

        await _policies.AddAcknowledgmentAsync(PolicyAcknowledgment.Create(policy, actor.EmployeeId.Value, _clock.UtcNow), cancellationToken);
        return await SavedAsync(policy, actor, PolicyMessages.Acknowledged, cancellationToken);
    }
}
