using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Application.Features.SuperAdmin.Queries;
using Workora.Application.Features.Tenancy.Common;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Handlers;

/// <summary>
/// Handles the platform tenant administration requests.
/// </summary>
public class TenantAdministrationHandler :
    IRequestHandler<GetTenantDetailsQuery, ApiResponse<TenantProfileDto>>,
    IRequestHandler<ChangeTenantSubscriptionCommand, ApiResponse<TenantProfileDto>>,
    IRequestHandler<SetTenantModuleOverridesCommand, ApiResponse<TenantProfileDto>>,
    IRequestHandler<ChangeTenantStatusCommand, ApiResponse<TenantProfileDto>>,
    IRequestHandler<UpdateOrganizationProfileCommand, ApiResponse<TenantProfileDto>>,
    IRequestHandler<RunTenantLifecycleCommand, ApiResponse<TenantLifecycleResult>>
{
    private readonly IGenericRepository<Tenant> _tenants;
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IUserRepository _users;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly ITenantSubscriptionReader _reader;
    private readonly ITenantLifecycleRunner _lifecycle;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantAdministrationHandler"/> class.
    /// </summary>
    public TenantAdministrationHandler(
        IGenericRepository<Tenant> tenants,
        ISubscriptionRepository subscriptions,
        IUserRepository users,
        ITenantSnapshotProvider snapshots,
        ITenantSubscriptionReader reader,
        ITenantLifecycleRunner lifecycle,
        IUnitOfWork unitOfWork)
    {
        _tenants = tenants;
        _subscriptions = subscriptions;
        _users = users;
        _snapshots = snapshots;
        _reader = reader;
        _lifecycle = lifecycle;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TenantProfileDto>> Handle(GetTenantDetailsQuery request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TenantProfileDto>> Handle(ChangeTenantSubscriptionCommand request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        if (tenant.Status == TenantStatus.Cancelled)
        {
            return ApiResponse<TenantProfileDto>.Fail(PlatformMessages.CancelledOrganizationCannotGetNewSubscription);
        }

        var plan = await _subscriptions.GetPlanWithModulesAsync(request.PlanUuid, cancellationToken);
        if (plan == null || !plan.IsActive)
        {
            return ApiResponse<TenantProfileDto>.Fail(PlatformMessages.SubscriptionPlanNotFound);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var current = await _subscriptions.GetCurrentAsync(tenant.Id, cancellationToken);
        var seatLimit = request.SeatLimit ?? plan.MaxEmployees;
        var companyLimit = request.CompanyLimit ?? plan.MaxCompanies;
        var isTrial = request.Status == "Trial";

        if (current == null || current.PlanId != plan.Id ||
            current.Status is SubscriptionStatus.Cancelled or SubscriptionStatus.Expired ||
            (current.Status == SubscriptionStatus.Trial) != isTrial)
        {
            // A new plan or a new kind of period: close the old row and start a new one (history is kept).
            current?.Close();
            var next = isTrial
                ? TenantSubscription.StartTrial(plan, today)
                : TenantSubscription.StartPaid(plan, today, request.EndDate, seatLimit, companyLimit);
            next.SetTerms(request.EndDate, seatLimit, companyLimit);
            next.AssignTenant(tenant.Id);

            // The old row must be saved as not current before the new current row (unique index).
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _subscriptions.AddAsync(next, cancellationToken);
        }
        else
        {
            current.SetTerms(request.EndDate, seatLimit, companyLimit);
            if (!isTrial)
            {
                current.MarkPaid(request.EndDate);
            }
        }

        // Paying (or a new trial) lifts Expired and PastDue. A suspension is lifted only by Reactivate.
        if (tenant.Status is TenantStatus.Expired or TenantStatus.PastDue or TenantStatus.Trial)
        {
            if (isTrial)
            {
                tenant.StartTrial();
            }
            else
            {
                tenant.Activate();
            }

            _tenants.Update(tenant);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken), PlatformMessages.SubscriptionUpdated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TenantProfileDto>> Handle(SetTenantModuleOverridesCommand request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        var wanted = request.Overrides.ToDictionary(o => o.ModuleCode.Trim().ToUpperInvariant(), o => o.IsEnabled);
        var existing = await _subscriptions.GetOverridesAsync(tenant.Id, cancellationToken);

        foreach (var row in existing)
        {
            if (wanted.TryGetValue(row.ModuleCode, out var enabled))
            {
                row.Set(enabled);
                wanted.Remove(row.ModuleCode);
            }
            else
            {
                _subscriptions.RemoveOverride(row);
            }
        }

        foreach (var (code, enabled) in wanted)
        {
            var row = TenantModuleOverride.Create(code, enabled);
            row.AssignTenant(tenant.Id);
            await _subscriptions.AddOverrideAsync(row, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken), PlatformMessages.ModulesUpdated);
    }

    /// <inheritdoc />
    /// <summary>Changes the organization's name, contact details, country and time zone (FR-02.4).</summary>
    public async Task<ApiResponse<TenantProfileDto>> Handle(UpdateOrganizationProfileCommand request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        if (tenant.DataPurgedAt != null)
        {
            return ApiResponse<TenantProfileDto>.Fail(PlatformMessages.PurgedOrganizationCannotBeChanged);
        }

        tenant.UpdateProfile(
            request.Name,
            request.PrimaryEmail,
            string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone,
            string.IsNullOrWhiteSpace(request.LegalName) ? null : request.LegalName);
        tenant.SetRegion(request.CountryCode, request.TimeZone);
        _tenants.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken), PlatformMessages.OrganizationUpdated);
    }

    public async Task<ApiResponse<TenantProfileDto>> Handle(ChangeTenantStatusCommand request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        var current = await _subscriptions.GetCurrentAsync(tenant.Id, cancellationToken);

        switch (request.Action)
        {
            case TenantStatusAction.Suspend:
                if (tenant.Status == TenantStatus.Cancelled)
                {
                    return ApiResponse<TenantProfileDto>.Fail(PlatformMessages.CancelledOrganizationCannotBeSuspended);
                }

                tenant.Suspend(string.IsNullOrWhiteSpace(request.Reason) ? PlatformMessages.SuspendedByPlatformAdministrator : request.Reason.Trim());
                break;

            case TenantStatusAction.Reactivate:
                if (tenant.Status == TenantStatus.Cancelled)
                {
                    return ApiResponse<TenantProfileDto>.Fail(PlatformMessages.CancelledOrganizationCannotBeReactivated);
                }

                tenant.Activate();
                if (current?.Status == SubscriptionStatus.Trial)
                {
                    tenant.StartTrial();
                }
                else if (current?.Status == SubscriptionStatus.Expired)
                {
                    tenant.Expire();
                }

                break;

            case TenantStatusAction.Cancel:
                tenant.Cancel();
                current?.Cancel();
                await _users.BumpSecurityVersionForTenantAsync(tenant.Id, cancellationToken);
                break;

            default:
                return ApiResponse<TenantProfileDto>.Fail(PlatformMessages.UnknownAction);
        }

        _tenants.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken), string.Format(PlatformMessages.OrganizationStatusIsNowFormat, tenant.Status));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TenantLifecycleResult>> Handle(RunTenantLifecycleCommand request, CancellationToken cancellationToken)
    {
        var result = await _lifecycle.RunAsync(request.Today ?? DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken);
        return ApiResponse<TenantLifecycleResult>.Success(result);
    }

    private async Task<Tenant> LoadAsync(Guid tenantUuid, CancellationToken cancellationToken) =>
        await _tenants.GetFirstOrDefaultAsync(t => t.Uuid == tenantUuid, cancellationToken)
        ?? throw new NotFoundException("Organization", tenantUuid);
}
