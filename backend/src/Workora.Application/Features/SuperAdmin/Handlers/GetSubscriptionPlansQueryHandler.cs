using MediatR;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Application.Features.SuperAdmin.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Handlers;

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
