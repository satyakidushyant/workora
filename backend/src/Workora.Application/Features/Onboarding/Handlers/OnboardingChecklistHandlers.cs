using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Application.Features.Onboarding.Common;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Application.Features.Onboarding.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Handlers;

/// <summary>Handler for the company's onboarding checklist.</summary>
public class OnboardingChecklistHandlers :
    IRequestHandler<GetChecklistQuery, ApiResponse<IReadOnlyList<ChecklistItemDto>>>,
    IRequestHandler<CreateChecklistItemCommand, ApiResponse<ChecklistItemDto>>,
    IRequestHandler<UpdateChecklistItemCommand, ApiResponse<ChecklistItemDto>>,
    IRequestHandler<RemoveChecklistItemCommand, ApiResponse<bool>>,
    IRequestHandler<AddSuggestedChecklistCommand, ApiResponse<IReadOnlyList<ChecklistItemDto>>>
{
    /// <summary>The suggested checklist: the FR-15.1 tasks and the FR-14.4 documents.</summary>
    private static readonly (string Title, OnboardingOwner Owner, bool IsMandatory, int DueDays, OnboardingDocument? Document)[] Suggested =
    {
        (OnboardingMessages.SuggestAadhaar, OnboardingOwner.Employee, true, 0, OnboardingDocument.Aadhaar),
        (OnboardingMessages.SuggestPan, OnboardingOwner.Employee, true, 0, OnboardingDocument.Pan),
        (OnboardingMessages.SuggestPhoto, OnboardingOwner.Employee, true, 0, OnboardingDocument.Photo),
        (OnboardingMessages.SuggestEducation, OnboardingOwner.Employee, true, 7, OnboardingDocument.Education),
        (OnboardingMessages.SuggestBank, OnboardingOwner.Employee, true, 7, OnboardingDocument.BankProof),
        (OnboardingMessages.SuggestPolicies, OnboardingOwner.Employee, true, 3, null),
        (OnboardingMessages.SuggestEmail, OnboardingOwner.It, true, -1, null),
        (OnboardingMessages.SuggestLaptop, OnboardingOwner.It, true, 0, null),
        (OnboardingMessages.SuggestIdCard, OnboardingOwner.Admin, true, 3, null),
        (OnboardingMessages.SuggestAttendance, OnboardingOwner.Hr, true, 0, null),
        (OnboardingMessages.SuggestBankDetails, OnboardingOwner.Hr, true, 10, null),
        (OnboardingMessages.SuggestIntro, OnboardingOwner.Manager, false, 1, null),
    };

    private readonly IOnboardingRepository _onboarding;
    private readonly IOnboardingActorResolver _actors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OnboardingChecklistHandlers(IOnboardingRepository onboarding, IOnboardingActorResolver actors, IUnitOfWork unitOfWork, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _onboarding = onboarding;
        _actors = actors;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ChecklistItemDto>>> Handle(GetChecklistQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.SeesAll || companyId == null) return ApiResponse<IReadOnlyList<ChecklistItemDto>>.Fail(OnboardingMessages.ActionNotAllowed);
        var items = await _onboarding.GetChecklistAsync(companyId.Value, cancellationToken);
        return ApiResponse<IReadOnlyList<ChecklistItemDto>>.Success(items.Select(ChecklistItemDto.From).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ChecklistItemDto>> Handle(CreateChecklistItemCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.CanManage || companyId == null) return ApiResponse<ChecklistItemDto>.Fail(OnboardingMessages.ActionNotAllowed);

        var order = await _onboarding.NextChecklistSortOrderAsync(companyId.Value, cancellationToken);
        var item = OnboardingChecklist.Create(companyId.Value, request.Title, request.Description, request.Owner, request.IsMandatory,
            request.DueDays, request.DocumentType, order);
        await _onboarding.AddChecklistItemAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ChecklistItemDto>.Success(ChecklistItemDto.From(item), OnboardingMessages.ChecklistItemAdded);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ChecklistItemDto>> Handle(UpdateChecklistItemCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (!actor.CanManage) return ApiResponse<ChecklistItemDto>.Fail(OnboardingMessages.ActionNotAllowed);
        var item = await _onboarding.GetChecklistItemAsync(await _ids.IdOrNoMatchAsync<OnboardingChecklist>(request.Id, cancellationToken), cancellationToken);
        if (item == null) return ApiResponse<ChecklistItemDto>.Fail(OnboardingMessages.ChecklistItemNotFound);

        item.Update(request.Title, request.Description, request.Owner, request.IsMandatory, request.DueDays, request.DocumentType);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ChecklistItemDto>.Success(ChecklistItemDto.From(item), OnboardingMessages.ChecklistItemUpdated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(RemoveChecklistItemCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (!actor.CanManage) return ApiResponse<bool>.Fail(OnboardingMessages.ActionNotAllowed);
        var item = await _onboarding.GetChecklistItemAsync(await _ids.IdOrNoMatchAsync<OnboardingChecklist>(request.Id, cancellationToken), cancellationToken);
        if (item == null) return ApiResponse<bool>.Fail(OnboardingMessages.ChecklistItemNotFound);

        item.Remove();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, OnboardingMessages.ChecklistItemRemoved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ChecklistItemDto>>> Handle(AddSuggestedChecklistCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.CanManage || companyId == null) return ApiResponse<IReadOnlyList<ChecklistItemDto>>.Fail(OnboardingMessages.ActionNotAllowed);

        var existing = await _onboarding.GetChecklistAsync(companyId.Value, cancellationToken);
        var titles = existing.Select(c => c.Title).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = Suggested.Where(s => !titles.Contains(s.Title)).ToList();
        if (missing.Count == 0) return ApiResponse<IReadOnlyList<ChecklistItemDto>>.Fail(OnboardingMessages.NothingToAdd);

        var order = await _onboarding.NextChecklistSortOrderAsync(companyId.Value, cancellationToken);
        foreach (var s in missing)
        {
            await _onboarding.AddChecklistItemAsync(
                OnboardingChecklist.Create(companyId.Value, s.Title, null, s.Owner, s.IsMandatory, s.DueDays, s.Document, order++), cancellationToken);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var items = await _onboarding.GetChecklistAsync(companyId.Value, cancellationToken);
        return ApiResponse<IReadOnlyList<ChecklistItemDto>>.Success(items.Select(ChecklistItemDto.From).ToList(), OnboardingMessages.SuggestedItemsAdded);
    }
}
