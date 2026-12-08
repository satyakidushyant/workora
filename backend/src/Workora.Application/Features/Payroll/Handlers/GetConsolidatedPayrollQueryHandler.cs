using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Handles <see cref="GetConsolidatedPayrollQuery"/> over every company the caller is allowed (FR-28.8).</summary>
public sealed class GetConsolidatedPayrollQueryHandler : IRequestHandler<GetConsolidatedPayrollQuery, ApiResponse<ConsolidatedPayrollDto>>
{
    private readonly IConsolidatedPayrollReader _reader;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="GetConsolidatedPayrollQueryHandler"/> class.</summary>
    /// <param name="reader">Reads payroll across companies.</param>
    /// <param name="tenant">The caller's tenant and allowed companies.</param>
    /// <param name="clock">The clock.</param>
    public GetConsolidatedPayrollQueryHandler(IConsolidatedPayrollReader reader, ITenantContext tenant, IDateTimeProvider clock)
    {
        _reader = reader;
        _tenant = tenant;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ConsolidatedPayrollDto>> Handle(GetConsolidatedPayrollQuery request, CancellationToken cancellationToken)
    {
        var companyIds = _tenant.AllowedCompanyIds;
        if (!_tenant.HasTenant || companyIds.Count == 0) return ApiResponse<ConsolidatedPayrollDto>.Fail(ConsolidatedPayrollMessages.NoCompany);

        var (from, to) = ConsolidatedPayroll.Range(request.From, request.To, _clock.UtcNow);
        var span = ConsolidatedPayroll.MonthsBetween(from, to);
        if (span < 1) return ApiResponse<ConsolidatedPayrollDto>.Fail(ConsolidatedPayrollMessages.RangeBackwards);
        if (span > ConsolidatedPayrollLimits.MaxMonths) return ApiResponse<ConsolidatedPayrollDto>.Fail(ConsolidatedPayrollMessages.RangeTooLong);
        var companies = await _reader.CompaniesAsync(companyIds, cancellationToken);
        var runs = await _reader.RunsAsync(companyIds, ConsolidatedPayroll.Key(from), ConsolidatedPayroll.Key(to), cancellationToken);
        var finalRuns = runs.Where(r => r.Status is PayrollStatus.Approved or PayrollStatus.Disbursed).Select(r => r.Id).ToList();
        var payslips = await _reader.PayslipsAsync(finalRuns, ConsolidatedPayroll.Codes, cancellationToken);
        return ApiResponse<ConsolidatedPayrollDto>.Success(ConsolidatedPayroll.Build(companies, runs, payslips, from, to));
    }
}
