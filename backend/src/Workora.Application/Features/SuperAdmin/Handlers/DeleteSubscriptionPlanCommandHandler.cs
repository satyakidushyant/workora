using MediatR;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Handlers;

/// <summary>
/// Handler for <see cref="DeleteSubscriptionPlanCommand"/>.
/// </summary>
public class DeleteSubscriptionPlanCommandHandler : IRequestHandler<DeleteSubscriptionPlanCommand, ApiResponse<bool>>
{
    private readonly IGenericRepository<SubscriptionPlan> _planRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISubscriptionRepository _subscriptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteSubscriptionPlanCommandHandler"/> class.
    /// </summary>
    public DeleteSubscriptionPlanCommandHandler(
        IGenericRepository<SubscriptionPlan> planRepository,
        IUnitOfWork unitOfWork,
        ISubscriptionRepository subscriptions)
    {
        _subscriptions = subscriptions;
        _planRepository = planRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executes deletion of a subscription plan.
    /// </summary>
    public async Task<ApiResponse<bool>> Handle(DeleteSubscriptionPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await _planRepository.GetFirstOrDefaultAsync(p => p.Uuid == request.Uuid, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<bool>.Fail(PlatformMessages.SubscriptionPlanNotFound);
        }

        if (await _subscriptions.IsPlanInUseAsync(plan.Id, cancellationToken))
        {
            return ApiResponse<bool>.Fail(PlatformMessages.ThisPlanIsUsedByAt);
        }

        _planRepository.Remove(plan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, PlatformMessages.SubscriptionPlanDeleted);
    }
}
