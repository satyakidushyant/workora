using AutoMapper;
using MediatR;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="CancelPayrollRunCommand"/>.
/// </summary>
public class CancelPayrollRunCommandHandler : IRequestHandler<CancelPayrollRunCommand, ApiResponse<PayrollRunDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IExpenseClaimRepository _expenseClaimRepository;
    private readonly IOvertimeRequestRepository _overtimeRepository;
    private readonly ILeaveEncashmentRepository _encashments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CancelPayrollRunCommandHandler"/> class.
    /// </summary>
    public CancelPayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        ILoanRepository loanRepository,
        IExpenseClaimRepository expenseClaimRepository,
        IOvertimeRequestRepository overtimeRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILeaveEncashmentRepository encashments)
    {
        _encashments = encashments;
        _payrollRepository = payrollRepository;
        _loanRepository = loanRepository;
        _expenseClaimRepository = expenseClaimRepository;
        _overtimeRepository = overtimeRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(CancelPayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(request.Id, cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.RunNotFound);
        }

        if (run.Status == PayrollStatus.Disbursed)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.PaidPayrollCannotBeCancelled);
        }

        if (run.Status == PayrollStatus.Cancelled)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.ThisPayrollIsAlreadyCancelled);
        }

        if (!run.IsOffCycle && await _payrollRepository.HasOffCycleRunsAsync(run.CompanyId, run.PeriodMonth, run.PeriodYear, cancellationToken))
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.CancelOffCycleRunsFirst);
        }

        if (run.Status == PayrollStatus.Approved)
        {
            // Give back what the approval settled: instalments become due again, claims and overtime payable again.
            foreach (var instalment in await _loanRepository.GetEmisPaidByRunAsync(run.Id, cancellationToken))
            {
                instalment.MarkAsUnpaid();
                instalment.LoanRecord.ReverseRepayment(instalment.EmiAmount);
            }

            foreach (var claim in await _expenseClaimRepository.GetPaidByRunAsync(run.Id, cancellationToken))
            {
                claim.UndoReimbursement();
            }

            foreach (var overtime in await _overtimeRepository.GetPaidByRunAsync(run.Id, cancellationToken))
            {
                overtime.UndoPayment();
            }

            foreach (var encashment in await _encashments.GetPaidByRunAsync(run.Id, cancellationToken))
            {
                encashment.UndoPayment();
            }
        }

        run.Cancel();
        _payrollRepository.Update(run);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayrollRunDto>.Success(_mapper.Map<PayrollRunDto>(run), PayrollMessages.PayrollRunCancelled);
    }
}
