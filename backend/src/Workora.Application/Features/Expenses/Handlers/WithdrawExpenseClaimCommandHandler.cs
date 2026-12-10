using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Handlers;

/// <summary>
/// Handles <see cref="WithdrawExpenseClaimCommand"/>: only the employee's own request, and only while it waits for a decision.
/// </summary>
public sealed class WithdrawExpenseClaimCommandHandler : IRequestHandler<WithdrawExpenseClaimCommand, ApiResponse<ExpenseClaimDto>>
{
    private readonly IExpenseClaimRepository _claims;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="WithdrawExpenseClaimCommandHandler"/> class.
    /// </summary>
    public WithdrawExpenseClaimCommandHandler(IExpenseClaimRepository repository, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _claims = repository;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExpenseClaimDto>> Handle(WithdrawExpenseClaimCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(error!);
        }

        var item = await _claims.GetWithEmployeeAsync(request.Id, cancellationToken);
        if (item == null || item.EmployeeId != employee.Id)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ExpenseMessages.ClaimNotFound);
        }

        if (!item.IsPending)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ExpenseMessages.OnlyPendingClaimCanBeWithdrawn);
        }

        item.Withdraw();
        _claims.Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<ExpenseClaimDto>.Success(ExpenseClaimDto.From(item, null), ExpenseMessages.ClaimWithdrawn);
    }
}
