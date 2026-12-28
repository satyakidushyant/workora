using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetPayrollRunByIdQuery"/>.
/// </summary>
public class GetPayrollRunByIdQueryHandler : IRequestHandler<GetPayrollRunByIdQuery, ApiResponse<PayrollRunDetailDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPayrollRunByIdQueryHandler"/> class.
    /// </summary>
    public GetPayrollRunByIdQueryHandler(IPayrollRepository payrollRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _payrollRepository = payrollRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollRunDetailDto>> Handle(GetPayrollRunByIdQuery request, CancellationToken cancellationToken)
    {
        var run = await _payrollRepository.GetWithPayslipsAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.Id, cancellationToken), cancellationToken);
        if (run == null)
        {
            return ApiResponse<PayrollRunDetailDto>.Fail(PayrollMessages.RunNotFound);
        }

        var dto = await _mapper.Map<PayrollRunDetailDto>(run).WithUuidsAsync(run, _ids, cancellationToken);
        return ApiResponse<PayrollRunDetailDto>.Success(dto);
    }
}
