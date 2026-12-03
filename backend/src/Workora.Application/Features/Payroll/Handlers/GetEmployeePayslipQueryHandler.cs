using AutoMapper;
using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="GetEmployeePayslipQueryHandler"/> class.
    /// </summary>
    public GetEmployeePayslipQueryHandler(IGenericRepository<Payslip> payslipRepository, IPayrollRepository payrollRepository, IMapper mapper)
    {
        _payslipRepository = payslipRepository;
        _payrollRepository = payrollRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayslipDto>> Handle(GetEmployeePayslipQuery request, CancellationToken cancellationToken)
    {
        var match = await _payslipRepository.GetFirstOrDefaultAsync(
            p => p.PayrollRunId == request.PayrollRunId && p.EmployeeId == request.EmployeeId, cancellationToken);
        var payslip = match == null ? null : await _payrollRepository.GetPayslipByIdAsync(match.Id, cancellationToken);
        if (payslip == null)
        {
            return ApiResponse<PayslipDto>.Fail(ResponseMessage.PayslipNotFound.GetDescription());
        }

        return ApiResponse<PayslipDto>.Success(_mapper.Map<PayslipDto>(payslip), ResponseMessage.PayslipRetrieved.GetDescription());
    }
}
