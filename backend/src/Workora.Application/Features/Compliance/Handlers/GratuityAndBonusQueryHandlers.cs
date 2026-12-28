using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

/// <summary>
/// Handler for the gratuity provision of the active company.
/// </summary>
public class GetGratuityReportQueryHandler : IRequestHandler<GetGratuityReportQuery, ApiResponse<GratuityReportDto>>
{
    private readonly IEmployeeRepository _employees;
    private readonly ISalaryStructureRepository _salaries;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetGratuityReportQueryHandler"/> class.
    /// </summary>
    public GetGratuityReportQueryHandler(IEmployeeRepository employees, ISalaryStructureRepository salaries, ITenantContext tenant, IDateTimeProvider clock)
    {
        _employees = employees;
        _salaries = salaries;
        _tenant = tenant;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GratuityReportDto>> Handle(GetGratuityReportQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId() ?? -1;
        var asOf = request.AsOf ?? DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);
        var employees = (await _employees.GetExportListAsync(companyId: companyId, cancellationToken: cancellationToken))
            .Where(e => e.CompanyId == companyId && e.HireDate <= asOf && (e.TerminationDate == null || e.TerminationDate > asOf))
            .OrderBy(e => e.EmployeeCode)
            .ToList();

        var rows = new List<GratuityRowDto>();
        var withoutSalary = 0;
        foreach (var e in employees)
        {
            var service = GratuityRules.ServiceOn(e.HireDate, asOf);
            var assignment = await _salaries.GetActiveEmployeeAssignmentAsync(e.Id, asOf, cancellationToken);
            decimal? basic = assignment?.BaseSalary;
            if (basic == null)
            {
                withoutSalary++;
            }

            rows.Add(new GratuityRowDto(
                e.Uuid,
                e.EmployeeCode,
                $"{e.FirstName} {e.LastName}".Trim(),
                e.Department?.Name,
                e.HireDate,
                service.Years,
                service.Months,
                service.CountedYears,
                basic,
                basic == null ? 0m : GratuityRules.Amount(basic.Value, service.CountedYears),
                GratuityRules.IsPayable(service)));
        }

        return ApiResponse<GratuityReportDto>.Success(new GratuityReportDto(
            asOf, rows, rows.Sum(r => r.Amount), rows.Count(r => r.Payable), withoutSalary));
    }
}

/// <summary>
/// Handler for the statutory bonus of the active company.
/// </summary>
public class GetBonusReportQueryHandler : IRequestHandler<GetBonusReportQuery, ApiResponse<BonusReportDto>>
{
    private readonly IPayrollRepository _payroll;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetBonusReportQueryHandler"/> class.
    /// </summary>
    public GetBonusReportQueryHandler(IPayrollRepository payroll, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _payroll = payroll;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BonusReportDto>> Handle(GetBonusReportQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenant.ResolveCompanyId() ?? -1;
        var (from, to) = TaxYear.PeriodRange(request.FinancialYearStart);
        var payslips = await _payroll.GetCompanyPayslipsForPeriodAsync(companyId, from, to, cancellationToken);

        var employees = await _ids.FindUuidsAsync<Employee>(payslips.Select(p => p.EmployeeId).Distinct().ToList(), cancellationToken);

        var rows = new List<BonusRowDto>();
        var notEligible = 0;
        foreach (var group in payslips.GroupBy(p => p.EmployeeId))
        {
            var wages = group.Select(p => BonusRules.MonthWages(StatutoryRules.Amount(p, PayrollCodes.Basic))).Where(w => w != null).Select(w => w!.Value).ToList();
            if (wages.Count == 0)
            {
                notEligible++;
                continue;
            }

            var latest = group.OrderBy(p => p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth).Last();
            var bonusWages = wages.Sum();
            rows.Add(new BonusRowDto(employees.GetValueOrDefault(group.Key), latest.EmployeeCode, latest.EmployeeName, wages.Count, bonusWages, BonusRules.Bonus(bonusWages, request.Rate)));
        }

        rows = rows.OrderBy(r => r.EmployeeCode).ToList();
        var months = payslips.Select(p => p.PayrollRun.PeriodYear * 12 + p.PayrollRun.PeriodMonth).Distinct().Count();
        return ApiResponse<BonusReportDto>.Success(new BonusReportDto(
            request.FinancialYearStart, request.Rate, rows, rows.Sum(r => r.BonusWages), rows.Sum(r => r.Bonus), notEligible, months));
    }
}
