using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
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
    private readonly ISalaryArrearRepository _arrears;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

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
        ILeaveEncashmentRepository encashments,
        ISalaryArrearRepository arrears,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _encashments = encashments;
        _arrears = arrears;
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
        var run = await _payrollRepository.GetWithPayslipsAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.Id, cancellationToken), cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.RunNotFound);
        }

        var closedYear = await _payrollRepository.GetClosedFinancialYearNameAsync(run.CompanyId, run.PeriodYear, run.PeriodMonth, cancellationToken);
        if (closedYear != null)
        {
            return ApiResponse<PayrollRunDto>.Fail(string.Format(PayrollMessages.FinancialYearClosedFormat, closedYear));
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

        // Arrears worked out against this month's payslips: once one is paid the month stands; otherwise they go with it.
        var arrearsOfMonth = run.Status == PayrollStatus.Approved && !run.IsOffCycle
            ? await _arrears.GetForMonthAsync(run.CompanyId, run.PeriodYear, run.PeriodMonth, cancellationToken)
            : new List<SalaryArrear>();
        if (arrearsOfMonth.Any(a => a.PayrollRunId.HasValue))
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.ArrearsAlreadyPaid);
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

            foreach (var arrear in await _arrears.GetPaidByRunAsync(run.Id, cancellationToken))
            {
                arrear.UndoPayment();
            }

            // Calculated again, the month pays the revised salary itself.
            foreach (var arrear in arrearsOfMonth)
            {
                _arrears.Remove(arrear);
            }
        }

        run.Cancel();
        _payrollRepository.Update(run);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PayrollRunDto>.Success(await _mapper.Map<PayrollRunDto>(run).WithUuidsAsync(run, _ids, cancellationToken), PayrollMessages.PayrollRunCancelled);
    }
}
