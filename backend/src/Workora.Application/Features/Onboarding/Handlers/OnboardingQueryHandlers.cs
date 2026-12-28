using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Onboarding.Common;
using Workora.Application.Features.Onboarding.DTOs;
using Workora.Application.Features.Onboarding.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Onboarding.Handlers;

/// <summary>Handler for reading onboardings and their documents.</summary>
public class OnboardingQueryHandlers :
    IRequestHandler<GetOnboardingsQuery, ApiResponse<OnboardingPageDto>>,
    IRequestHandler<GetOnboardingQuery, ApiResponse<OnboardingDetailDto>>,
    IRequestHandler<GetEmployeeOnboardingQuery, ApiResponse<EmployeeOnboardingDto>>,
    IRequestHandler<GetMyOnboardingQuery, ApiResponse<EmployeeOnboardingDto>>,
    IRequestHandler<GetOnboardingDocumentQuery, ApiResponse<OnboardingDocumentFile>>
{
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    private readonly IOnboardingRepository _onboarding;
    private readonly IEmployeeRepository _employees;
    private readonly IOnboardingActorResolver _actors;
    private readonly IFileStorageService _storage;
    private readonly IDateTimeProvider _clock;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OnboardingQueryHandlers(IOnboardingRepository onboarding, IEmployeeRepository employees, IOnboardingActorResolver actors,
        IFileStorageService storage, IDateTimeProvider clock, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _onboarding = onboarding;
        _employees = employees;
        _actors = actors;
        _storage = storage;
        _clock = clock;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(Ist).DateTime);

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingPageDto>> Handle(GetOnboardingsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.SeesAll || companyId == null) return ApiResponse<OnboardingPageDto>.Fail(OnboardingMessages.ActionNotAllowed);

        var today = Today;
        var monthStart = new DateTimeOffset(new DateOnly(today.Year, today.Month, 1).ToDateTime(TimeOnly.MinValue), Ist);
        var (items, total) = await _onboarding.GetPagedAsync(companyId.Value, request.Status, request.OverdueOnly, request.SearchTerm, today,
            request.PageNumber, request.PageSize, cancellationToken);
        var (inProgress, overdue, toCheck, completed) = await _onboarding.CountAsync(companyId.Value, today, monthStart, cancellationToken);
        return ApiResponse<OnboardingPageDto>.Success(new OnboardingPageDto(
            items.Select(o => OnboardingDto.From(o, today)).ToList(), total, request.PageNumber, request.PageSize,
            new OnboardingCountsDto(inProgress, overdue, toCheck, completed)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingDetailDto>> Handle(GetOnboardingQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var onboarding = await _onboarding.GetDetailAsync(await _ids.IdOrNoMatchAsync<Domain.Entities.Onboarding>(request.Id, cancellationToken), cancellationToken);
        return onboarding == null || !actor.CanSee(onboarding)
            ? ApiResponse<OnboardingDetailDto>.Fail(OnboardingMessages.OnboardingNotFound)
            : ApiResponse<OnboardingDetailDto>.Success(OnboardingDetailDto.From(onboarding, actor, Today));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeOnboardingDto>> Handle(GetEmployeeOnboardingQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null) return ApiResponse<EmployeeOnboardingDto>.Fail(OnboardingMessages.OnboardingNotFound);
        var isSelf = actor.EmployeeId == employee.Id;
        if (!actor.SeesAll && !isSelf && !actor.IsManagerOf(employee))
            return ApiResponse<EmployeeOnboardingDto>.Fail(OnboardingMessages.ActionNotAllowed);

        var onboarding = await _onboarding.GetForEmployeeAsync(employee.Id, cancellationToken);
        var canStart = actor.CanManage
            && (onboarding == null || onboarding.Status == OnboardingStatus.Cancelled)
            && employee.EmploymentStatus is not (EmploymentStatus.Resigned or EmploymentStatus.Terminated);
        return ApiResponse<EmployeeOnboardingDto>.Success(new EmployeeOnboardingDto(
            onboarding == null ? null : OnboardingDetailDto.From(onboarding, actor, Today), canStart));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeOnboardingDto>> Handle(GetMyOnboardingQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (actor.EmployeeId == null) return ApiResponse<EmployeeOnboardingDto>.Fail(OnboardingMessages.NotAnEmployee);

        var onboarding = await _onboarding.GetForEmployeeAsync(actor.EmployeeId.Value, cancellationToken);
        var visible = onboarding != null && onboarding.Status != OnboardingStatus.Cancelled;
        return ApiResponse<EmployeeOnboardingDto>.Success(new EmployeeOnboardingDto(
            visible ? OnboardingDetailDto.From(onboarding!, actor, Today) : null, false));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OnboardingDocumentFile>> Handle(GetOnboardingDocumentQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var onboardingId = await _onboarding.GetOnboardingIdOfItemAsync(await _ids.IdOrNoMatchAsync<OnboardingItem>(request.ItemId, cancellationToken), cancellationToken);
        var onboarding = onboardingId.HasValue ? await _onboarding.GetDetailAsync(onboardingId.Value, cancellationToken) : null;
        var item = onboarding?.Items.FirstOrDefault(i => i.Uuid == request.ItemId);
        if (onboarding == null || item == null || !actor.CanSee(onboarding) || !actor.Actions(onboarding, item).Download)
            return ApiResponse<OnboardingDocumentFile>.Fail(OnboardingMessages.DocumentNotFound);

        var stream = await _storage.OpenReadAsync(item.FileKey!, cancellationToken);
        return stream == null
            ? ApiResponse<OnboardingDocumentFile>.Fail(OnboardingMessages.DocumentNotFound)
            : ApiResponse<OnboardingDocumentFile>.Success(new OnboardingDocumentFile(stream, item.FileName ?? "document",
                item.ContentType ?? ContentTypes.OctetStream));
    }
}
