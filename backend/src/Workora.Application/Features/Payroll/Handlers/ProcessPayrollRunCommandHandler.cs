using AutoMapper;
using MediatR;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="ProcessPayrollRunCommandHandler"/> class.
    /// </summary>
    public ProcessPayrollRunCommandHandler(
        IPayrollRepository payrollRepository,
        IPayrollRunBuilder builder,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _payrollRepository = payrollRepository;
        _builder = builder;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDto>> Handle(ProcessPayrollRunCommand request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(request.PayrollRunId, cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollRunDto>.Fail(ResponseMessage.PayrollRunNotFound.GetDescription());
        }

        if (!run.CanRecalculate)
        {
            return ApiResponse<PayrollRunDto>.Fail(run.Status == PayrollStatus.Disbursed
                ? "This payroll has already been paid."
                : "This payroll is approved. Cancel it before calculating it again.");
        }

        var withoutSalary = await _builder.BuildAsync(run, cancellationToken);
        _payrollRepository.Update(run);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<PayrollRunDto>(run) with { EmployeesWithoutSalary = withoutSalary };
        return ApiResponse<PayrollRunDto>.Success(dto, ResponseMessage.PayrollRunCalculated.GetDescription());
    }
}
