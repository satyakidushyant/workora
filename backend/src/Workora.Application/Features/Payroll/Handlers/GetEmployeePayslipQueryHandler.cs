using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetEmployeePayslipQuery"/>: one employee's payslip in a run, with its lines.
/// </summary>
public class GetEmployeePayslipQueryHandler : IRequestHandler<GetEmployeePayslipQuery, ApiResponse<PayslipDto>>
{
    private readonly IGenericRepository<Payslip> _payslipRepository;
    private readonly IPayrollRepository _payrollRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeePayslipQueryHandler"/> class.
    /// </summary>
    public GetEmployeePayslipQueryHandler(IGenericRepository<Payslip> payslipRepository, IPayrollRepository payrollRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _payslipRepository = payslipRepository;
        _payrollRepository = payrollRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayslipDto>> Handle(GetEmployeePayslipQuery request, CancellationToken cancellationToken)
    {
        var employeeId = await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId, cancellationToken);
        var runId = await _ids.IdOrNoMatchAsync<PayrollRun>(request.PayrollRunId, cancellationToken);
        var match = await _payslipRepository.GetFirstOrDefaultAsync(
            p => p.PayrollRunId == runId && p.EmployeeId == employeeId, cancellationToken);
        var payslip = match == null ? null : await _payrollRepository.GetPayslipByIdAsync(match.Id, cancellationToken);
        if (payslip == null)
        {
            return ApiResponse<PayslipDto>.Fail(PayrollMessages.PayslipNotFound);
        }

        return ApiResponse<PayslipDto>.Success(_mapper.Map<PayslipDto>(payslip) with { EmployeeId = request.EmployeeId }, PayrollMessages.PayslipRetrieved);
    }
}
