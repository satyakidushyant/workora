using FluentValidation;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Tenants;

/// <summary>
/// Gets an organization's profile, subscription, usage and modules (platform).
/// </summary>
/// <param name="TenantUuid">The organization (tenant) uuid.</param>
public record GetTenantDetailsQuery(Guid TenantUuid) : IRequest<ApiResponse<TenantProfileDto>>;

/// <summary>
/// Changes an organization's plan, status (Trial or Active), period end and limits (platform billing).
/// </summary>
/// <param name="TenantUuid">The organization uuid.</param>
/// <param name="PlanId">The plan.</param>
/// <param name="Status">"Active" (paid) or "Trial".</param>
/// <param name="EndDate">Last day of the period; null for open-ended.</param>
/// <param name="SeatLimit">Seat limit; the plan's when null.</param>
/// <param name="CompanyLimit">Company limit; the plan's when null.</param>
public record ChangeTenantSubscriptionCommand(
    Guid TenantUuid,
    int PlanId,
    string Status,
    DateOnly? EndDate,
    int? SeatLimit,
    int? CompanyLimit) : IRequest<ApiResponse<TenantProfileDto>>;

/// <summary>
/// Replaces an organization's module overrides (add-ons and removals).
/// </summary>
/// <param name="TenantUuid">The organization uuid.</param>
/// <param name="Overrides">The complete new override list.</param>
public record SetTenantModuleOverridesCommand(Guid TenantUuid, List<ModuleOverrideDto> Overrides) : IRequest<ApiResponse<TenantProfileDto>>;

/// <summary>
/// Lifecycle actions a platform user can take on an organization.
/// </summary>
public enum TenantStatusAction
{
    /// <summary>Suspend: users other than its TenantAdmins cannot sign in.</summary>
    Suspend = 1,

    /// <summary>Reactivate a suspended, expired or past-due organization.</summary>
    Reactivate = 2,

    /// <summary>Cancel: nobody can sign in; every session ends.</summary>
    Cancel = 3
}

/// <summary>
/// Suspends, reactivates or cancels an organization.
/// </summary>
/// <param name="TenantUuid">The organization uuid.</param>
/// <param name="Action">The action.</param>
/// <param name="Reason">Optional reason (shown to the organization for a suspension).</param>
public record ChangeTenantStatusCommand(Guid TenantUuid, TenantStatusAction Action, string? Reason = null) : IRequest<ApiResponse<TenantProfileDto>>;

/// <summary>
/// Runs the lifecycle rules now (normally hourly) — for operations and tests.
/// </summary>
/// <param name="Today">The date to evaluate; today (UTC) when null.</param>
public record RunTenantLifecycleCommand(DateOnly? Today = null) : IRequest<ApiResponse<TenantLifecycleResult>>;

/// <summary>
/// Validator for <see cref="ChangeTenantSubscriptionCommand"/>.
/// </summary>
public class ChangeTenantSubscriptionCommandValidator : AbstractValidator<ChangeTenantSubscriptionCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ChangeTenantSubscriptionCommandValidator"/> class.
    /// </summary>
    public ChangeTenantSubscriptionCommandValidator()
    {
        RuleFor(x => x.PlanId).GreaterThan(0);
        RuleFor(x => x.Status).Must(s => s is "Active" or "Trial").WithMessage("Status must be Active or Trial.");
        RuleFor(x => x.EndDate).NotNull().When(x => x.Status == "Trial").WithMessage("A trial needs an end date.");
        RuleFor(x => x.SeatLimit).GreaterThan(0).When(x => x.SeatLimit.HasValue);
        RuleFor(x => x.CompanyLimit).GreaterThan(0).When(x => x.CompanyLimit.HasValue);
    }
}

/// <summary>
/// Validator for <see cref="SetTenantModuleOverridesCommand"/>.
/// </summary>
public class SetTenantModuleOverridesCommandValidator : AbstractValidator<SetTenantModuleOverridesCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetTenantModuleOverridesCommandValidator"/> class.
    /// </summary>
    public SetTenantModuleOverridesCommandValidator()
    {
        RuleFor(x => x.Overrides).NotNull();
        RuleForEach(x => x.Overrides)
            .Must(o => ModuleCodes.IsKnown(o.ModuleCode.Trim().ToUpperInvariant()))
            .WithMessage(o => "Unknown module code.");
        RuleFor(x => x.Overrides)
            .Must(list => list.Select(o => o.ModuleCode.Trim().ToUpperInvariant()).Distinct().Count() == list.Count)
            .WithMessage("Each module may appear only once.");
    }
}

/// <summary>
/// Handles the platform tenant administration requests.
/// </summary>
public class TenantAdministrationHandler :
    IRequestHandler<GetTenantDetailsQuery, ApiResponse<TenantProfileDto>>,
    IRequestHandler<ChangeTenantSubscriptionCommand, ApiResponse<TenantProfileDto>>,
    IRequestHandler<SetTenantModuleOverridesCommand, ApiResponse<TenantProfileDto>>,
    IRequestHandler<ChangeTenantStatusCommand, ApiResponse<TenantProfileDto>>,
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
            return ApiResponse<TenantProfileDto>.Fail("A cancelled organization cannot get a new subscription.");
        }

        var plan = await _subscriptions.GetPlanWithModulesAsync(request.PlanId, cancellationToken);
        if (plan == null || !plan.IsActive)
        {
            return ApiResponse<TenantProfileDto>.Fail("Subscription plan not found.");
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

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken), "Subscription updated.");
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

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken), "Modules updated.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TenantProfileDto>> Handle(ChangeTenantStatusCommand request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        var current = await _subscriptions.GetCurrentAsync(tenant.Id, cancellationToken);

        switch (request.Action)
        {
            case TenantStatusAction.Suspend:
                if (tenant.Status == TenantStatus.Cancelled)
                {
                    return ApiResponse<TenantProfileDto>.Fail("A cancelled organization cannot be suspended.");
                }

                tenant.Suspend(string.IsNullOrWhiteSpace(request.Reason) ? "Suspended by platform administrator." : request.Reason.Trim());
                break;

            case TenantStatusAction.Reactivate:
                if (tenant.Status == TenantStatus.Cancelled)
                {
                    return ApiResponse<TenantProfileDto>.Fail("A cancelled organization cannot be reactivated.");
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
                return ApiResponse<TenantProfileDto>.Fail("Unknown action.");
        }

        _tenants.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _snapshots.InvalidateAsync(tenant.Uuid, cancellationToken);

        return ApiResponse<TenantProfileDto>.Success(await TenantProfileMapper.MapAsync(tenant, _reader, cancellationToken), $"Organization status is now {tenant.Status}.");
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
