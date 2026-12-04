using AutoMapper;
using MediatR;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="DisbursePayrollRunCommand"/>.
/// </summary>
public class DisbursePayrollRunCommandHandler : IRequestHandler<DisbursePayrollRunCommand, ApiResponse<PayrollRunDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="DisbursePayrollRunCommandHandler"/> class.
    /// </summary>
    public DisbursePayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        IUnitOfWork unitOfWork,
        INotifier notifier,
        IMapper mapper)
    {
        _payrollRepository = payrollRepository;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(DisbursePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(request.Id, cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.RunNotFound);
        }

        if (run.Status != PayrollStatus.Approved)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.RunMustBeApprovedToDisburse);
        }

        run.Disburse();
        await _notifier.NotifyAsync(NotificationRecipients.Employees(run.Payslips.Select(p => p.EmployeeId).ToArray()),
            NotificationTexts.PayslipReady(run.PeriodMonth, run.PeriodYear), cancellationToken);
        _payrollRepository.Update(run);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<PayrollRunDto>(run);
        return ApiResponse<PayrollRunDto>.Success(dto, PayrollMessages.RunDisbursed);
    }
}
