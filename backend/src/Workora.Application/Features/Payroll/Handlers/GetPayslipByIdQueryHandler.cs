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
/// Handler for <see cref="GetPayslipByIdQuery"/>.
/// </summary>
public class GetPayslipByIdQueryHandler : IRequestHandler<GetPayslipByIdQuery, ApiResponse<PayslipDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPayslipByIdQueryHandler"/> class.
    /// </summary>
    public GetPayslipByIdQueryHandler(IPayrollRepository payrollRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _payrollRepository = payrollRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayslipDto>> Handle(GetPayslipByIdQuery request, CancellationToken cancellationToken)
    {
        var payslip = await _payrollRepository.GetPayslipByIdAsync(await _ids.IdOrNoMatchAsync<Payslip>(request.Id, cancellationToken), cancellationToken);
        if (payslip == null)
        {
            return ApiResponse<PayslipDto>.Fail(PayrollMessages.PayslipNotFound);
        }

        var dto = _mapper.Map<PayslipDto>(payslip) with
        {
            EmployeeId = await _ids.FindUuidAsync<Employee>(payslip.EmployeeId, cancellationToken) ?? Guid.Empty,
        };
        return ApiResponse<PayslipDto>.Success(dto);
    }
}
