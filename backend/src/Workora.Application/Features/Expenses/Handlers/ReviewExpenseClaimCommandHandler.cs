using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.Common;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Handlers;

/// <summary>Handler for <see cref="ReviewExpenseClaimCommand"/>.</summary>
public class ReviewExpenseClaimCommandHandler : IRequestHandler<ReviewExpenseClaimCommand, ApiResponse<ExpenseClaimDto>>
{
    private readonly IExpenseClaimRepository _claims;
    private readonly IExpenseReviewerResolver _reviewers;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewExpenseClaimCommandHandler(IExpenseClaimRepository claims, IExpenseReviewerResolver reviewers, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _claims = claims;
        _reviewers = reviewers;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExpenseClaimDto>> Handle(ReviewExpenseClaimCommand request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var claim = await _claims.GetWithEmployeeAsync(request.Id, cancellationToken);
        if (claim == null || !reviewer.CanSee(claim))
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ResponseMessage.ExpenseClaimNotFound.GetDescription());
        }

        if (claim.EmployeeId == reviewer.EmployeeId)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ResponseMessage.CannotReviewOwnRequest.GetDescription());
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
            return ApiResponse<ExpenseClaimDto>.Fail(ResponseMessage.ExpenseClaimActionNotAllowed.GetDescription());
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

        _claims.Update(claim);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var message = request.Action == ExpenseReviewAction.Reject ? ResponseMessage.ExpenseClaimRejected : ResponseMessage.ExpenseClaimApproved;
        return ApiResponse<ExpenseClaimDto>.Success(ExpenseClaimDto.From(claim, reviewer), message.GetDescription());
    }
}
