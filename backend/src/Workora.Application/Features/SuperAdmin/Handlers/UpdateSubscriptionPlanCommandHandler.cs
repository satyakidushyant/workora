using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Handlers;

/// <summary>
/// Handler for <see cref="UpdateSubscriptionPlanCommand"/>. Changing a plan's modules clears the cached
/// snapshot of every tenant on that plan, so the change applies at once.
/// </summary>
public class UpdateSubscriptionPlanCommandHandler : IRequestHandler<UpdateSubscriptionPlanCommand, ApiResponse<SubscriptionPlanDto>>
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateSubscriptionPlanCommandHandler"/> class.
    /// </summary>
    public UpdateSubscriptionPlanCommandHandler(
        ISubscriptionRepository subscriptions,
        ITenantSnapshotProvider snapshots,
        IUnitOfWork unitOfWork)
    {
        _subscriptions = subscriptions;
        _snapshots = snapshots;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executes the update of a subscription plan.
    /// </summary>
    public async Task<ApiResponse<SubscriptionPlanDto>> Handle(UpdateSubscriptionPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await _subscriptions.GetPlanWithModulesAsync(request.Uuid, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<SubscriptionPlanDto>.Fail(PlatformMessages.SubscriptionPlanNotFound);
        }

        // Registering an organization needs an active plan, so the last one cannot be switched off (FR-01.1).
        if (plan.IsActive && !request.IsActive && !await _subscriptions.AnyOtherActivePlanAsync(plan.Id, cancellationToken))
        {
            return ApiResponse<SubscriptionPlanDto>.Fail(PlatformMessages.LastActivePlan);
        }

        plan.Update(
            request.Name,
            request.Description,
            request.Price,
            request.MaxEmployees,
            request.BillingCycle,
            request.IsActive);

        plan.UpdateLimits(
            request.MaxCompanies ?? plan.MaxCompanies,
            request.TrialDays ?? plan.TrialDays,
            request.IsPublic ?? plan.IsPublic);

        if (request.Modules != null)
        {
            plan.SetModules(ModuleCodes.Core.Concat(request.Modules));
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Existing subscriptions keep their own seat/company limits; modules come from the plan.
        foreach (var tenantUuid in await _subscriptions.GetTenantUuidsOnPlanAsync(plan.Id, cancellationToken))
        {
            await _snapshots.InvalidateAsync(tenantUuid, cancellationToken);
        }

        return ApiResponse<SubscriptionPlanDto>.Success(SubscriptionPlanDto.From(plan), PlatformMessages.SubscriptionPlanUpdated);
    }
}
