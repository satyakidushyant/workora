using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Handles <see cref="GetPayrollCoverageQuery"/> for the active company (FR-28.1).</summary>
public sealed class GetPayrollCoverageQueryHandler : IRequestHandler<GetPayrollCoverageQuery, ApiResponse<PayrollCoverageDto>>
{
    private readonly IPayrollRepository _payroll;
    private readonly IBranchRepository _branches;
    private readonly IEmployeeRepository _employees;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the <see cref="GetPayrollCoverageQueryHandler"/> class.</summary>
    /// <param name="payroll">Payroll runs.</param>
    /// <param name="branches">Branches.</param>
    /// <param name="employees">Employees.</param>
    /// <param name="tenant">The active company.</param>
    public GetPayrollCoverageQueryHandler(IPayrollRepository payroll, IBranchRepository branches, IEmployeeRepository employees, ITenantContext tenant)
    {
        _payroll = payroll;
        _branches = branches;
        _employees = employees;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayrollCoverageDto>> Handle(GetPayrollCoverageQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.ResolveCompanyId() is not int companyId)
        {
            return ApiResponse<PayrollCoverageDto>.Fail(PayrollMessages.ValidCompanyIDIsRequired);
        }

        var runs = await _payroll.GetRegularRunsForPeriodAsync(companyId, request.Month, request.Year, cancellationToken);
        var branches = await _branches.GetByCompanyIdAsync(companyId, cancellationToken);
        var employees = await _employees.GetExportListAsync(companyId: companyId, cancellationToken: cancellationToken);
        return ApiResponse<PayrollCoverageDto>.Success(PayrollCoverage.Build(companyId, request.Year, request.Month, runs, branches, employees),
            PayrollMessages.CoverageRetrieved);
    }
}
