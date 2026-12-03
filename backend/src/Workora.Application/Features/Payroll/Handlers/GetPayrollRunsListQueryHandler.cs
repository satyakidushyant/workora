using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>
/// Handler for <see cref="GetPayrollRunsListQuery"/>: the company's runs, newest month first, with payslip counts.
/// </summary>
public class GetPayrollRunsListQueryHandler : IRequestHandler<GetPayrollRunsListQuery, ApiResponse<PagedResponse<PayrollRunDto>>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPayrollRunsListQueryHandler"/> class.
    /// </summary>
    public GetPayrollRunsListQueryHandler(IPayrollRepository payrollRepository, ITenantContext tenantContext, IMapper mapper)
    {
        _payrollRepository = payrollRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<PayrollRunDto>>> Handle(GetPayrollRunsListQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenantContext.ResolveCompanyId(request.CompanyId);
        var runs = await _payrollRepository.GetPagedRunsAsync(request.PageNumber, request.PageSize, companyId, request.Status, cancellationToken);
        var totalCount = await _payrollRepository.GetRunsCountAsync(companyId, request.Status, cancellationToken);
        var counts = await _payrollRepository.GetPayslipCountsAsync(runs.Select(r => r.Id).ToList(), cancellationToken);

        var dtos = runs
            .Select(r => _mapper.Map<PayrollRunDto>(r) with { TotalEmployees = counts.GetValueOrDefault(r.Id) })
            .ToList();
        return ApiResponse<PagedResponse<PayrollRunDto>>.Success(
            new PagedResponse<PayrollRunDto>(dtos, totalCount, request.PageNumber, request.PageSize));
    }
}
