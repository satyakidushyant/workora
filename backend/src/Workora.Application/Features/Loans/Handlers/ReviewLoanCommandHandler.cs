using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="ApproveLoanCommand"/> and <see cref="RejectLoanCommand"/>.</summary>
public class ReviewLoanCommandHandler :
    IRequestHandler<ApproveLoanCommand, ApiResponse<LoanDto>>,
    IRequestHandler<RejectLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewLoanCommandHandler(ILoanRepository loans, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _loans = loans;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(ApproveLoanCommand request, CancellationToken cancellationToken)
    {
        var (loan, error) = await LoadPendingAsync(request.Id, cancellationToken);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        if (request.DisbursementDate < loan.DisbursementDate.AddMonths(-1) || request.DisbursementDate > loan.DisbursementDate.AddMonths(6))
        {
            return ApiResponse<LoanDto>.Fail("Choose a payout date.",
                new List<FieldError> { new("disbursementDate", "Pay out within six months of the request.") });
        }

        loan.Approve(await _self.CurrentUserIdAsync(cancellationToken), request.DisbursementDate);
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _loans.GetWithSchedulesAsync(loan.Id, cancellationToken);
        return ApiResponse<LoanDto>.Success(LoanDto.From(saved!, true), ResponseMessage.LoanApproved.GetDescription());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(RejectLoanCommand request, CancellationToken cancellationToken)
    {
        var (loan, error) = await LoadPendingAsync(request.Id, cancellationToken);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        loan.Reject(await _self.CurrentUserIdAsync(cancellationToken), request.Reason.Trim());
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<LoanDto>.Success(LoanDto.From(loan, true), ResponseMessage.LoanRejected.GetDescription());
    }

    private async Task<(LoanRecord? Loan, string? Error)> LoadPendingAsync(int id, CancellationToken cancellationToken)
    {
        var loan = await _loans.GetWithSchedulesAsync(id, cancellationToken);
        if (loan == null)
        {
            return (null, ResponseMessage.LoanNotFound.GetDescription());
        }

        if (loan.Status != LoanStatus.PendingApproval)
        {
            return (null, ResponseMessage.LoanNotPending.GetDescription());
        }

        var (me, _) = await _self.ResolveAsync(cancellationToken);
        if (me != null && me.Id == loan.EmployeeId)
        {
            return (null, ResponseMessage.CannotReviewOwnRequest.GetDescription());
        }

        return (loan, null);
    }
}
