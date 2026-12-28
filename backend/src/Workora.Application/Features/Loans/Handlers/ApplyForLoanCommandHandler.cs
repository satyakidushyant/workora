using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="ApplyForLoanCommand"/>.</summary>
public class ApplyForLoanCommandHandler : IRequestHandler<ApplyForLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanySettings _settings;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ApplyForLoanCommandHandler(ILoanRepository loans, ISelfServiceEmployeeResolver self, IDateTimeProvider clock, IUnitOfWork unitOfWork,
        ICompanySettings settings, IEntityIdResolver ids)
    {
        _ids = ids;
        _settings = settings;
        _loans = loans;
        _self = self;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LoanDto>> Handle(ApplyForLoanCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<LoanDto>.Fail(error!);
        }

        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.YouCannotApplyAfterLeavingCompany);
        }

        var existing = await _loans.GetByEmployeeIdAsync(employee.Id, cancellationToken);
        if (existing.Any(l => l.IsAwaitingDecision))
        {
            return ApiResponse<LoanDto>.Fail(LoanMessages.RequestAlreadyPending);
        }

        // The largest loan and the longest repayment are the company's settings.
        var maxAmount = await _settings.GetAsync(employee.CompanyId, CompanySettingCatalog.LoanMaxAmount, cancellationToken);
        if (request.PrincipalAmount > maxAmount)
        {
            var message = string.Format(LoanMessages.MostYouCanAskForFormat, CompanySettingCatalog.Amount(maxAmount));
            return ApiResponse<LoanDto>.Fail(message, new List<FieldError> { new("principalAmount", message) });
        }
        var maxTenure = (int)await _settings.GetAsync(employee.CompanyId, CompanySettingCatalog.LoanMaxTenure, cancellationToken);
        if (request.TenureMonths > maxTenure)
        {
            var message = string.Format(LoanMessages.RepayOverMonthsFormat, maxTenure);
            return ApiResponse<LoanDto>.Fail(message, new List<FieldError> { new("tenureMonths", message) });
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);
        var loan = LoanRecord.Create(employee.CompanyId, employee.Id, request.LoanType, request.PrincipalAmount,
            request.TenureMonths, request.Reason.Trim(), today);
        await _loans.AddAsync(loan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _loans.GetWithSchedulesAsync(loan.Id, cancellationToken);
        return ApiResponse<LoanDto>.Success(await LoanDto.WithScheduleAsync(saved!, _ids, cancellationToken), LoanMessages.Applied);
    }
}
