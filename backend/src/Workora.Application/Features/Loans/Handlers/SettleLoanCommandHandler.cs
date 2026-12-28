using System.Globalization;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="SettleLoanCommand"/>.</summary>
public class SettleLoanCommandHandler : IRequestHandler<SettleLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public SettleLoanCommandHandler(ILoanRepository loans, ISelfServiceEmployeeResolver self, ITenantContext tenant,
        IDateTimeProvider clock, INotifier notifier, IUnitOfWork unitOfWork, ICurrentUserService currentUser, IEntityIdResolver ids)
    {
        _ids = ids;
        _currentUser = currentUser;
        _loans = loans;
        _self = self;
        _tenant = tenant;
        _clock = clock;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(SettleLoanCommand request, CancellationToken cancellationToken)
    {
        // Checked here as well as on the endpoint, because the HR admin role passes every endpoint policy.
        if (!_currentUser.HasPermission(PolicyNames.Loans.Approve))
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.OnlyFinanceCloses);
        }

        var loan = await _loans.GetWithSchedulesAsync(await _ids.IdOrNoMatchAsync<LoanRecord>(request.Id, cancellationToken), cancellationToken);
        if (loan == null)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.NotFound);
        }

        if (_tenant.ResolveCompanyId() is not int companyId || companyId != loan.CompanyId)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.NotInThisCompany);
        }

        if (loan.Status != LoanStatus.Active)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.NotActive);
        }

        var (me, _) = await _self.ResolveAsync(cancellationToken);
        if (me != null && me.Id == loan.EmployeeId)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.CannotSettleOwn);
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        if (request.SettledOn < loan.DisbursementDate || request.SettledOn > today)
        {
            var message = string.Format(CultureInfo.InvariantCulture, LoanMessages.SettleBetweenFormat,
                loan.DisbursementDate.ToString("d MMM yyyy", CultureInfo.InvariantCulture));
            return ApiResponse<LoanDto>.Fail(message, new List<FieldError> { new("settledOn", message) });
        }

        var left = loan.RemainingBalance;
        loan.Settle(request.Kind, request.SettledOn, await _self.CurrentUserIdAsync(cancellationToken), request.Note.Trim());
        _loans.Update(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifier.NotifyAsync(NotificationRecipients.Employees(new[] { loan.EmployeeId }),
            NotificationTexts.LoanSettled(request.Kind == LoanClosureKind.PaidOff, left, request.SettledOn), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<LoanDto>.Success(await LoanDto.WithScheduleAsync(loan, _ids, cancellationToken),
            request.Kind == LoanClosureKind.PaidOff ? LoanMessages.PaidOff : LoanMessages.WrittenOff);
    }
}
