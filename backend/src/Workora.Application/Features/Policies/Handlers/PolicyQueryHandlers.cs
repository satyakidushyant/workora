using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Policies.Common;
using Workora.Application.Features.Policies.DTOs;
using Workora.Application.Features.Policies.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Handlers;

/// <summary>Handler for reading policies, their versions and files, and who acknowledged them.</summary>
public class PolicyQueryHandlers :
    IRequestHandler<GetPoliciesQuery, ApiResponse<PolicyPageDto>>,
    IRequestHandler<GetPolicyQuery, ApiResponse<PolicyDetailDto>>,
    IRequestHandler<GetPolicyVersionQuery, ApiResponse<PolicyVersionDto>>,
    IRequestHandler<GetPolicyFileQuery, ApiResponse<PolicyFile>>,
    IRequestHandler<GetPolicyAcknowledgmentsQuery, ApiResponse<PolicyAcknowledgmentPageDto>>
{
    private readonly IPolicyRepository _policies;
    private readonly IPolicyActorResolver _actors;
    private readonly IPolicyViewBuilder _views;
    private readonly IFileStorageService _storage;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public PolicyQueryHandlers(IPolicyRepository policies, IPolicyActorResolver actors, IPolicyViewBuilder views, IFileStorageService storage,
        ITenantContext tenant,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _policies = policies;
        _actors = actors;
        _views = views;
        _storage = storage;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyPageDto>> Handle(GetPoliciesQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!(actor.CanView || actor.CanManage) || companyId == null) return ApiResponse<PolicyPageDto>.Fail(PolicyMessages.ActionNotAllowed);

        var counts = new PolicyCountsDto(0, 0, 0,
            actor.EmployeeId.HasValue ? await _policies.CountToAcknowledgeAsync(companyId.Value, actor.EmployeeId.Value, cancellationToken) : 0);
        if (actor.CanManage)
        {
            var (published, drafts, archived) = await _policies.CountAsync(companyId.Value, cancellationToken);
            counts = counts with { Published = published, Drafts = drafts, Archived = archived };
        }

        // Without a linked employee there is nothing to acknowledge.
        if (request.ToAcknowledge && !actor.EmployeeId.HasValue)
        {
            return ApiResponse<PolicyPageDto>.Success(new PolicyPageDto(Array.Empty<PolicyListItemDto>(), 0, request.PageNumber, request.PageSize, counts));
        }

        var (items, total) = await _policies.GetPagedAsync(companyId.Value, publishedOnly: !actor.CanManage, actor.CanManage ? request.Status : null,
            request.Category, request.SearchTerm, request.ToAcknowledge ? actor.EmployeeId : null, request.PageNumber, request.PageSize, cancellationToken);
        var rows = await _views.ListAsync(items, actor, companyId.Value, cancellationToken);
        return ApiResponse<PolicyPageDto>.Success(new PolicyPageDto(rows, total, request.PageNumber, request.PageSize, counts));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyDetailDto>> Handle(GetPolicyQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var policy = await _policies.GetDetailAsync(await _ids.IdOrNoMatchAsync<Policy>(request.Id, cancellationToken), cancellationToken);
        if (policy == null || !actor.CanSee(policy)) return ApiResponse<PolicyDetailDto>.Fail(PolicyMessages.NotFound);
        return ApiResponse<PolicyDetailDto>.Success(await _views.DetailAsync(policy, actor, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyVersionDto>> Handle(GetPolicyVersionQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var version = await _policies.GetVersionAsync(await _ids.IdOrNoMatchAsync<PolicyVersion>(request.VersionId, cancellationToken), cancellationToken);
        var visible = version != null && version.Policy.Uuid == request.Id && actor.CanSee(version.Policy) && (version.IsPublished || actor.CanManage);
        return visible
            ? ApiResponse<PolicyVersionDto>.Success(PolicyVersionDto.From(version!))
            : ApiResponse<PolicyVersionDto>.Fail(PolicyMessages.VersionNotFound);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyFile>> Handle(GetPolicyFileQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var version = await _policies.GetVersionAsync(await _ids.IdOrNoMatchAsync<PolicyVersion>(request.VersionId, cancellationToken), cancellationToken);
        var visible = version?.FileKey != null && actor.CanSee(version.Policy) && (version.IsPublished || actor.CanManage);
        if (!visible) return ApiResponse<PolicyFile>.Fail(PolicyMessages.VersionNotFound);

        var stream = await _storage.OpenReadAsync(version!.FileKey!, cancellationToken);
        return stream == null
            ? ApiResponse<PolicyFile>.Fail(PolicyMessages.VersionNotFound)
            : ApiResponse<PolicyFile>.Success(new PolicyFile(stream, version.FileName!, version.ContentType!));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PolicyAcknowledgmentPageDto>> Handle(GetPolicyAcknowledgmentsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var policy = await _policies.GetDetailAsync(await _ids.IdOrNoMatchAsync<Policy>(request.Id, cancellationToken), cancellationToken);
        if (policy == null || !actor.CanManage) return ApiResponse<PolicyAcknowledgmentPageDto>.Fail(PolicyMessages.NotFound);
        var current = policy.Current;
        if (current == null || !policy.RequiresAcknowledgment) return ApiResponse<PolicyAcknowledgmentPageDto>.Fail(PolicyMessages.NoAcknowledgmentNeeded);

        var (items, total) = await _policies.GetAcknowledgmentsAsync(policy.CompanyId, current.Id, request.Filter, await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken), request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        var acknowledged = (await _policies.CountAcknowledgedAsync(policy.CompanyId, new[] { current.Id }, cancellationToken)).GetValueOrDefault(current.Id);
        var audience = await _policies.CountAudienceAsync(policy.CompanyId, cancellationToken);
        var rows = items.Select(e => new PolicyAcknowledgmentRowDto(e.EmployeeUuid, $"{e.FirstName} {e.LastName}".Trim(), e.EmployeeCode, e.DepartmentName,
            e.AcknowledgedAt)).ToList();
        return ApiResponse<PolicyAcknowledgmentPageDto>.Success(new PolicyAcknowledgmentPageDto(rows, total, request.PageNumber, request.PageSize,
            current.Number, acknowledged, audience));
    }
}
