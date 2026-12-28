using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Application.Features.Onboarding.Common;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Handlers;

/// <summary>Handler for starting, working through and cancelling onboardings.</summary>
public class OnboardingCommandHandlers :
    IRequestHandler<StartOnboardingCommand, ApiResponse<OnboardingDetailDto>>,
    IRequestHandler<AddOnboardingItemCommand, ApiResponse<OnboardingDetailDto>>,
    IRequestHandler<MoveOnboardingItemCommand, ApiResponse<OnboardingDetailDto>>,
    IRequestHandler<UploadOnboardingDocumentCommand, ApiResponse<OnboardingDetailDto>>,
    IRequestHandler<CancelOnboardingCommand, ApiResponse<OnboardingDetailDto>>
{
    private readonly IOnboardingRepository _onboarding;
    private readonly IEmployeeRepository _employees;
    private readonly IOnboardingActorResolver _actors;
    private readonly IFileStorageService _storage;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OnboardingCommandHandlers(IOnboardingRepository onboarding, IEmployeeRepository employees, IOnboardingActorResolver actors,
        IFileStorageService storage, IDateTimeProvider clock, IUnitOfWork unitOfWork, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _onboarding = onboarding;
        _employees = employees;
        _actors = actors;
        _storage = storage;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<T> FieldFail<T>(string field, string message) =>
        ApiResponse<T>.Fail(message, new List<FieldError> { new(field, message) });

    private static ApiResponse<OnboardingDetailDto> NotFound() => ApiResponse<OnboardingDetailDto>.Fail(OnboardingMessages.OnboardingNotFound);

    private static ApiResponse<OnboardingDetailDto> NotAllowed() => ApiResponse<OnboardingDetailDto>.Fail(OnboardingMessages.ActionNotAllowed);

    private async Task<ApiResponse<OnboardingDetailDto>> SavedAsync(Domain.Entities.Onboarding onboarding, OnboardingActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _onboarding.GetDetailAsync(onboarding.Id, cancellationToken);
        return ApiResponse<OnboardingDetailDto>.Success(OnboardingDetailDto.From(saved!, actor, Today), message);
    }

    private async Task<(Domain.Entities.Onboarding? Onboarding, OnboardingItem? Item, OnboardingActor Actor)> LoadItemAsync(Guid itemId, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var onboardingId = await _onboarding.GetOnboardingIdOfItemAsync(await _ids.IdOrNoMatchAsync<OnboardingItem>(itemId, cancellationToken), cancellationToken);
        var onboarding = onboardingId.HasValue ? await _onboarding.GetDetailAsync(onboardingId.Value, cancellationToken) : null;
        if (onboarding == null || !actor.CanSee(onboarding)) return (null, null, actor);
        return (onboarding, onboarding.Items.First(i => i.Uuid == itemId), actor);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingDetailDto>> Handle(StartOnboardingCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.CanManage || companyId == null) return NotAllowed();

        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null || employee.CompanyId != companyId.Value)
            return FieldFail<OnboardingDetailDto>("employeeId", OnboardingMessages.ChooseEmployeeOfThisCompany);
        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
            return FieldFail<OnboardingDetailDto>("employeeId", OnboardingMessages.EmployeeHasLeft);
        if (await _onboarding.HasLiveAsync(employee.Id, cancellationToken))
            return FieldFail<OnboardingDetailDto>("employeeId", OnboardingMessages.AlreadyOnboarding);

        var checklist = await _onboarding.GetChecklistAsync(companyId.Value, cancellationToken);
        if (checklist.Count == 0) return ApiResponse<OnboardingDetailDto>.Fail(OnboardingMessages.ChecklistIsEmpty, errorCode: ErrorCodes.OnboardingChecklistEmpty);

        var onboarding = Domain.Entities.Onboarding.Start(companyId.Value, employee.Id, request.StartDate ?? employee.HireDate, checklist);
        await _onboarding.AddAsync(onboarding, cancellationToken);
        return await SavedAsync(onboarding, actor, OnboardingMessages.OnboardingStarted, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingDetailDto>> Handle(AddOnboardingItemCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var onboarding = await _onboarding.GetDetailAsync(await _ids.IdOrNoMatchAsync<Domain.Entities.Onboarding>(request.OnboardingId, cancellationToken), cancellationToken);
        if (onboarding == null || !actor.CanSee(onboarding)) return NotFound();
        if (!actor.Actions(onboarding).AddItem) return NotAllowed();

        onboarding.AddItem(request.Title, request.Description, request.Owner, request.IsMandatory, request.DueDate, request.DocumentType, _clock.UtcNow);
        return await SavedAsync(onboarding, actor, OnboardingMessages.ItemAdded, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingDetailDto>> Handle(MoveOnboardingItemCommand request, CancellationToken cancellationToken)
    {
        var (onboarding, item, actor) = await LoadItemAsync(request.ItemId, cancellationToken);
        if (onboarding == null || item == null) return ApiResponse<OnboardingDetailDto>.Fail(OnboardingMessages.ItemNotFound);

        var can = actor.Actions(onboarding, item);
        var now = _clock.UtcNow;
        var note = request.Note ?? string.Empty;
        var (allowed, apply) = request.Move switch
        {
            OnboardingItemMove.Complete => (can.Complete, (Action)(() => item.Complete(actor.Name, now))),
            OnboardingItemMove.SendBack => (can.SendBack, () => item.SendBack(note)),
            OnboardingItemMove.Waive => (can.Waive, () => item.Waive(note, actor.Name, now)),
            _ => (can.Reopen, item.Reopen)
        };
        if (!allowed) return NotAllowed();
        apply();
        onboarding.Refresh(now);
        return await SavedAsync(onboarding, actor, OnboardingMessages.ItemUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingDetailDto>> Handle(UploadOnboardingDocumentCommand request, CancellationToken cancellationToken)
    {
        var (onboarding, item, actor) = await LoadItemAsync(request.ItemId, cancellationToken);
        if (onboarding == null || item == null) return ApiResponse<OnboardingDetailDto>.Fail(OnboardingMessages.ItemNotFound);
        if (!actor.Actions(onboarding, item).Upload) return NotAllowed();

        var file = request.File!;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var contentType = OnboardingLimits.DocumentTypes[extension];
        var key = await _storage.UploadAsync(file.Content, file.FileName, OnboardingLimits.StorageModule, cancellationToken);
        item.Submit(key, Path.GetFileName(file.FileName), contentType, _clock.UtcNow);
        return await SavedAsync(onboarding, actor, OnboardingMessages.DocumentUploaded, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingDetailDto>> Handle(CancelOnboardingCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var onboarding = await _onboarding.GetDetailAsync(await _ids.IdOrNoMatchAsync<Domain.Entities.Onboarding>(request.Id, cancellationToken), cancellationToken);
        if (onboarding == null || !actor.CanSee(onboarding)) return NotFound();
        if (!actor.Actions(onboarding).Cancel) return NotAllowed();

        onboarding.Cancel(request.Reason);
        return await SavedAsync(onboarding, actor, OnboardingMessages.OnboardingCancelled, cancellationToken);
    }
}
