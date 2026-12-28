using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Notifications.Common;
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
/// Handler for <see cref="DisbursePayrollRunCommand"/>.
/// </summary>
public class DisbursePayrollRunCommandHandler : IRequestHandler<DisbursePayrollRunCommand, ApiResponse<PayrollRunDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="DisbursePayrollRunCommandHandler"/> class.
    /// </summary>
    public DisbursePayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        IUnitOfWork unitOfWork,
        INotifier notifier,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _payrollRepository = payrollRepository;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(DisbursePayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.Id, cancellationToken), cancellationToken);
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

        var dto = await _mapper.Map<PayrollRunDto>(run).WithUuidsAsync(run, _ids, cancellationToken);
        return ApiResponse<PayrollRunDto>.Success(dto, PayrollMessages.RunDisbursed);
    }
}
