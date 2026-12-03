using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries.TdsStatement;

/// <summary>
/// Gets an employee's yearly salary and TDS statement. With <c>EmployeeId</c> null it is the signed-in employee's.
/// </summary>
public record GetTdsStatementQuery(int? EmployeeId, int? FinancialYear) : IRequest<ApiResponse<TdsStatementDto>>;

/// <summary>
/// Handler for <see cref="GetTdsStatementQuery"/>.
/// </summary>
public class GetTdsStatementQueryHandler : IRequestHandler<GetTdsStatementQuery, ApiResponse<TdsStatementDto>>
{
    private readonly IEmployeeRepository _employees;
    private readonly IPayrollRepository _payroll;
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ICompanyRepository _companies;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public GetTdsStatementQueryHandler(
        IEmployeeRepository employees,
        IPayrollRepository payroll,
        ITaxDeclarationRepository declarations,
        ICompanyRepository companies,
        ISelfServiceEmployeeResolver self,
        IDateTimeProvider clock)
    {
        _employees = employees;
        _payroll = payroll;
        _declarations = declarations;
        _companies = companies;
        _self = self;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TdsStatementDto>> Handle(GetTdsStatementQuery request, CancellationToken cancellationToken)
    {
        Employee? employee;
        if (request.EmployeeId.HasValue)
        {
            employee = await _employees.GetByIdAsync(request.EmployeeId.Value, cancellationToken);
            if (employee == null)
            {
                return ApiResponse<TdsStatementDto>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
            }
        }
        else
        {
            var (self, error) = await _self.ResolveAsync(cancellationToken);
            if (self == null)
            {
                return ApiResponse<TdsStatementDto>.Fail(error!.Value.GetDescription());
            }

            employee = self;
        }

        var year = request.FinancialYear ?? TaxYear.Current(_clock.UtcNow);
        var (from, to) = TaxYear.PeriodRange(year);
        var payslips = (await _payroll.GetEmployeePayslipsForPeriodAsync(employee.Id, from, to, cancellationToken))
            .Where(p => p.PayrollRun.Status is PayrollStatus.Approved or PayrollStatus.Disbursed)
            .ToList();

        var months = TaxYear.Months(year).Select(m =>
        {
            var slips = payslips.Where(p => p.PayrollRun.PeriodYear == m.Year && p.PayrollRun.PeriodMonth == m.Month).ToList();
            return new TdsMonthDto(m.Month, m.Year, slips.Count > 0,
                slips.Sum(StatutoryRules.Wages),
                slips.Sum(p => StatutoryRules.Amount(p, StatutoryCodes.Tds)));
        }).ToList();

        var declaration = await _declarations.GetForEmployeeAsync(employee.Id, year, cancellationToken);
        var company = await _companies.GetByIdAsync(employee.CompanyId, cancellationToken);

        return ApiResponse<TdsStatementDto>.Success(new TdsStatementDto(
            employee.Id,
            employee.EmployeeCode,
            $"{employee.FirstName} {employee.LastName}".Trim(),
            employee.Pan,
            company?.Name ?? string.Empty,
            year,
            months,
            months.Sum(m => m.Gross),
            months.Sum(m => m.Tds),
            declaration == null ? null : TaxDeclarationMapper.ToDto(declaration)));
    }
}
