using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="ApplyForLoanCommand"/>.</summary>
public class ApplyForLoanCommandHandler : IRequestHandler<ApplyForLoanCommand, ApiResponse<LoanDto>>
{
    private readonly ILoanRepository _loans;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ApplyForLoanCommandHandler(ILoanRepository loans, ISelfServiceEmployeeResolver self, IDateTimeProvider clock, IUnitOfWork unitOfWork)
    {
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
            return ApiResponse<LoanDto>.Fail(error!.Value.GetDescription());
        }

        if (employee.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
        {
            return ApiResponse<LoanDto>.Fail("You cannot apply after leaving the company.");
        }

        var existing = await _loans.GetByEmployeeIdAsync(employee.Id, cancellationToken);
        if (existing.Any(l => l.Status == LoanStatus.PendingApproval))
        {
            return ApiResponse<LoanDto>.Fail(ResponseMessage.LoanRequestAlreadyPending.GetDescription());
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);
        var loan = LoanRecord.Create(employee.CompanyId, employee.Id, request.LoanType, request.PrincipalAmount,
            request.TenureMonths, request.Reason.Trim(), today);
        await _loans.AddAsync(loan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _loans.GetWithSchedulesAsync(loan.Id, cancellationToken);
        return ApiResponse<LoanDto>.Success(LoanDto.From(saved!, true), ResponseMessage.LoanApplied.GetDescription());
    }
}
