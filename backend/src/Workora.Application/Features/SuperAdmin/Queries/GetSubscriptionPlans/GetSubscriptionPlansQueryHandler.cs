using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Application.Common.Models;
using Workora.Shared.Responses;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.SuperAdmin.Queries.GetSubscriptionPlans;

/// <summary>
/// Handler for <see cref="GetSubscriptionPlansQuery"/>.
/// </summary>
public class GetSubscriptionPlansQueryHandler : IRequestHandler<GetSubscriptionPlansQuery, ApiResponse<IReadOnlyList<SubscriptionPlanDto>>>
{
    private readonly ISubscriptionRepository _subscriptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSubscriptionPlansQueryHandler"/> class.
    /// </summary>
    public GetSubscriptionPlansQueryHandler(ISubscriptionRepository subscriptions)
    {
        _subscriptions = subscriptions;
    }

    /// <summary>
    /// Handles fetching subscription plans list.
    /// </summary>
    public async Task<ApiResponse<IReadOnlyList<SubscriptionPlanDto>>> Handle(GetSubscriptionPlansQuery request, CancellationToken cancellationToken)
    {
        var plans = (await _subscriptions.GetPlansWithModulesAsync(cancellationToken))
            .Select(SubscriptionPlanDto.From)
            .ToList();

        return ApiResponse<IReadOnlyList<SubscriptionPlanDto>>.Success(plans, ResponseMessage.SubscriptionPlansRetrieved.GetDescription());
    }
}
