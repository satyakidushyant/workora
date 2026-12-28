using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.Common;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Handlers;

/// <summary>Handler for <see cref="ReviewExpenseClaimCommand"/>.</summary>
public class ReviewExpenseClaimCommandHandler : IRequestHandler<ReviewExpenseClaimCommand, ApiResponse<ExpenseClaimDto>>
{
    private readonly IExpenseClaimRepository _claims;
    private readonly IExpenseReviewerResolver _reviewers;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewExpenseClaimCommandHandler(IExpenseClaimRepository claims, IExpenseReviewerResolver reviewers, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork,
        INotifier notifier, IEntityIdResolver ids)
    {
        _ids = ids;
        _claims = claims;
        _reviewers = reviewers;
        _self = self;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExpenseClaimDto>> Handle(ReviewExpenseClaimCommand request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var claim = await _claims.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<ExpenseClaim>(request.Id, cancellationToken), cancellationToken);
        if (claim == null || !reviewer.CanSee(claim))
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ExpenseMessages.ClaimNotFound);
        }

        if (claim.EmployeeId == reviewer.EmployeeId)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(CommonMessages.CannotReviewOwnRequest);
        }

        var (managerApprove, financeApprove, reject) = reviewer.ActionsFor(claim);
        var allowed = request.Action switch
        {
            ExpenseReviewAction.ManagerApprove => managerApprove,
            ExpenseReviewAction.FinanceApprove => financeApprove,
            _ => reject
        };
        if (!allowed)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ExpenseMessages.ClaimActionNotAllowed);
        }

        var userId = await _self.CurrentUserIdAsync(cancellationToken);
        switch (request.Action)
        {
            case ExpenseReviewAction.ManagerApprove:
                claim.ApproveByManager(userId);
                break;
            case ExpenseReviewAction.FinanceApprove:
                claim.ApproveByFinance(userId);
                break;
            default:
                claim.Reject(request.Reason!.Trim());
                break;
        }

        var content = request.Action switch
        {
            ExpenseReviewAction.ManagerApprove => NotificationTexts.ExpenseManagerApproved(claim.Amount, claim.ExpenseDate),
            ExpenseReviewAction.FinanceApprove => NotificationTexts.ExpenseApproved(claim.Amount, claim.ExpenseDate),
            _ => NotificationTexts.ExpenseRejected(claim.Amount, claim.ExpenseDate, request.Reason!)
        };
        await _notifier.NotifyAsync(NotificationRecipients.Employees(claim.EmployeeId), content, cancellationToken);

        _claims.Update(claim);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var message = request.Action == ExpenseReviewAction.Reject ? ExpenseMessages.ClaimRejected : ExpenseMessages.ClaimApproved;
        return ApiResponse<ExpenseClaimDto>.Success(await ExpenseClaimDto.FromAsync(claim, reviewer, _ids, cancellationToken), message);
    }
}
