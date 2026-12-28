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
/// Handler for <see cref="ProcessPayrollRunCommand"/>: recalculates every payslip of a run that is not approved yet
/// (for example after salaries or employees changed).
/// </summary>
public class ProcessPayrollRunCommandHandler : IRequestHandler<ProcessPayrollRunCommand, ApiResponse<PayrollRunDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IPayrollRunBuilder _builder;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPayrollApprovalNotices _notices;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProcessPayrollRunCommandHandler"/> class.
    /// </summary>
    public ProcessPayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        IPayrollRunBuilder builder,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPayrollApprovalNotices notices,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _notices = notices;
        _payrollRepository = payrollRepository;
        _builder = builder;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(ProcessPayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.PayrollRunId, cancellationToken), cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.RunNotFound);
        }

        var closedYear = await _payrollRepository.GetClosedFinancialYearNameAsync(run.CompanyId, run.PeriodYear, run.PeriodMonth, cancellationToken);
        if (closedYear != null)
        {
            return ApiResponse<PayrollRunDto>.Fail(string.Format(PayrollMessages.FinancialYearClosedFormat, closedYear));
        }

        if (run.IsOffCycle)
        {
            return ApiResponse<PayrollRunDto>.Fail(PayrollMessages.OffCycleIsNotRecalculated);
        }

        if (!run.CanRecalculate)
        {
            return ApiResponse<PayrollRunDto>.Fail(run.Status == PayrollStatus.Disbursed
                ? PayrollMessages.ThisPayrollHasAlreadyBeenPaid
                : PayrollMessages.ThisPayrollIsApprovedCancelIt);
        }

        // A cancelled run brought back must not clash with the runs made for the month since (FR-28.1).
        var runs = await _payrollRepository.GetRegularRunsForPeriodAsync(run.CompanyId, run.PeriodMonth, run.PeriodYear, cancellationToken);
        var conflict = PayrollRunScope.Conflict(runs, run.BranchId, run.Branch?.Name, run.PeriodYear, run.PeriodMonth, run.Id);
        if (conflict != null)
        {
            return ApiResponse<PayrollRunDto>.Fail(conflict);
        }

        var withoutSalary = await _builder.BuildAsync(run, cancellationToken);
        _payrollRepository.Update(run);
        await _notices.RunCalculatedAsync(run, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = (await _mapper.Map<PayrollRunDto>(run).WithUuidsAsync(run, _ids, cancellationToken)) with { EmployeesWithoutSalary = withoutSalary };
        return ApiResponse<PayrollRunDto>.Success(dto, PayrollMessages.RunCalculated);
    }
}
