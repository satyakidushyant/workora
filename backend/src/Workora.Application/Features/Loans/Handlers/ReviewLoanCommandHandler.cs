using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="ApproveLoanCommand"/> and <see cref="RejectLoanCommand"/>.</summary>
public class ReviewLoanCommandHandler :
    IRequestHandler<ApproveLoanCommand, ApiResponse<LoanDto>>,
    IRequestHandler<RejectLoanCommand, ApiResponse<LoanDto>>,
    IRequestHandler<ForwardLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewLoanCommandHandler(ILoanRepository loans, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork, ICurrentUserService currentUser, IEntityIdResolver ids)
    {
        _ids = ids;
        _loans = loans;
        _self = self;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    private bool IsHr => _currentUser.HasPermission(PolicyNames.Loans.Review);

    private bool IsFinance => _currentUser.HasPermission(PolicyNames.Loans.Approve);

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(ForwardLoanCommand request, CancellationToken cancellationToken)
    {
        var (loan, error) = await LoadPendingAsync(request.Id, cancellationToken);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        if (loan.Status != LoanStatus.PendingApproval)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.NotWaitingForHr);
        }

        if (!IsHr)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.OnlyHrSendsOn);
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        loan.SendToFinance(await _self.CurrentUserIdAsync(cancellationToken), note);
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<LoanDto>.Success(await LoanDto.WithScheduleAsync(loan, _ids, cancellationToken), LoanMessages.SentToFinance);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(ApproveLoanCommand request, CancellationToken cancellationToken)
    {
        var (loan, error) = await LoadPendingAsync(request.Id, cancellationToken);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        // Finance approves what HR has checked; someone who does both steps may approve straight away.
        // Checked here as well as on the endpoint, because the HR admin role passes every endpoint policy.
        if (!IsFinance)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.OnlyFinanceApproves);
        }

        if (loan.Status == LoanStatus.PendingApproval && !IsHr)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.WaitingForHrFirst);
        }

        if (request.DisbursementDate < loan.DisbursementDate.AddMonths(-1) || request.DisbursementDate > loan.DisbursementDate.AddMonths(6))
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.ChoosePayoutDate,
                new List<FieldError> { new("disbursementDate", LoanMessages.PayOutWithinSixMonthsOf) });
        }

        loan.Approve(await _self.CurrentUserIdAsync(cancellationToken), request.DisbursementDate);
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _loans.GetWithSchedulesAsync(loan.Id, cancellationToken);
        return ApiResponse<LoanDto>.Success(await LoanDto.WithScheduleAsync(saved!, _ids, cancellationToken), LoanMessages.Approved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(RejectLoanCommand request, CancellationToken cancellationToken)
    {
        var (loan, error) = await LoadPendingAsync(request.Id, cancellationToken);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        // HR rejects at its step, finance at its own.
        if (loan.Status == LoanStatus.PendingApproval && !IsHr)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.WaitingForHrFirst);
        }

        if (loan.Status == LoanStatus.HrReviewed && !IsFinance)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.WaitingForFinance);
        }

        loan.Reject(await _self.CurrentUserIdAsync(cancellationToken), request.Reason.Trim());
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<LoanDto>.Success(await LoanDto.WithScheduleAsync(loan, _ids, cancellationToken), LoanMessages.Rejected);
    }

    private async Task<(LoanRecord? Loan, string? Error)> LoadPendingAsync(Guid id, CancellationToken cancellationToken)
    {
        var loan = await _loans.GetWithSchedulesAsync(await _ids.IdOrNoMatchAsync<LoanRecord>(id, cancellationToken), cancellationToken);
        if (loan == null)
        {
            return (null, LoanMessages.NotFound);
        }

        if (!loan.IsAwaitingDecision)
        {
            return (null, LoanMessages.NotPending);
        }

        var (me, _) = await _self.ResolveAsync(cancellationToken);
        if (me != null && me.Id == loan.EmployeeId)
        {
            return (null, CommonMessages.CannotReviewOwnRequest);
        }

        return (loan, null);
    }
}
