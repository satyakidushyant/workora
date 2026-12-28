using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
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
    private readonly IEmployeeRepository _employees;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPayrollRunByIdQueryHandler"/> class.
    /// </summary>
    public GetPayrollRunByIdQueryHandler(IPayrollRepository payrollRepository, IEmployeeRepository employees, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _payrollRepository = payrollRepository;
        _employees = employees;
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
        return ApiResponse<PayrollRunDetailDto>.Success(dto with { TaxedWithoutPan = await TaxedWithoutPanAsync(run, dto, cancellationToken) });
    }

    // The payslip line's name is what the calculation left behind, so the list matches the amounts even after a PAN is added.
    private async Task<IReadOnlyList<NoPanTaxDto>> TaxedWithoutPanAsync(PayrollRun run, PayrollRunDetailDto dto, CancellationToken cancellationToken)
    {
        if (run.Status is not (PayrollStatus.Draft or PayrollStatus.Calculated)) return [];

        // The dto's payslips are the run's, in the same order.
        var taxed = run.Payslips
            .Select((p, i) => (p.EmployeeId, Slip: dto.Payslips[i], Line: p.Items.FirstOrDefault(x => x.ComponentCode == IncomeTax.Code && x.ComponentName == IncomeTax.NoPanName)))
            .Where(x => x.Line != null)
            .ToList();
        if (taxed.Count == 0) return [];

        var withPan = await _employees.GetIdsWithPanAsync(taxed.Select(x => x.EmployeeId).ToList(), cancellationToken);
        return taxed
            .Select(x => new NoPanTaxDto(x.Slip.EmployeeId, x.Slip.EmployeeCode, x.Slip.EmployeeName, x.Line!.Amount, withPan.Contains(x.EmployeeId)))
            .OrderBy(x => x.EmployeeCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
