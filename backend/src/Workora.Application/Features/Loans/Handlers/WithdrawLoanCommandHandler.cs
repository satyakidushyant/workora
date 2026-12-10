using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>
/// Handles <see cref="WithdrawLoanCommand"/>: only the employee's own request, and only while it waits for a decision.
/// </summary>
public sealed class WithdrawLoanCommandHandler : IRequestHandler<WithdrawLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="WithdrawLoanCommandHandler"/> class.
    /// </summary>
    public WithdrawLoanCommandHandler(ILoanRepository repository, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _loans = repository;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(WithdrawLoanCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        var item = await _loans.GetWithSchedulesAsync(request.Id, cancellationToken);
        if (item == null || item.EmployeeId != employee.Id)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.NotFound);
        }

        if (!(item.Status == LoanStatus.PendingApproval))
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.OnlyPendingLoanCanBeWithdrawn);
        }

        item.Withdraw();
        _loans.Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<LoanDto>.Success(LoanDto.From(item, withSchedule: true), LoanMessages.LoanWithdrawn);
    }
}
