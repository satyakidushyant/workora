using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

/// <summary>
/// Handler for <see cref="DownloadForm16Query"/>: Form 16 (Form 130 from the tax year 2026-27) from the year's approved payroll, under the company's TAN and PAN (FR-29.6).
/// </summary>
public class DownloadForm16QueryHandler : IRequestHandler<DownloadForm16Query, ApiResponse<Form16File>>
{
    private readonly IEmployeeRepository _employees;
    private readonly IPayrollRepository _payroll;
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ICompanyRepository _companies;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICompanyLogoStore _logos;
    private readonly IDateTimeProvider _clock;
    private readonly ITenantContext _tenant;

    /// <summary>Initializes a new instance of the handler.</summary>
    public DownloadForm16QueryHandler(IEmployeeRepository employees, IPayrollRepository payroll, ITaxDeclarationRepository declarations,
        ICompanyRepository companies, ISelfServiceEmployeeResolver self, ICompanyLogoStore logos, IDateTimeProvider clock, ITenantContext tenant)
    {
        _employees = employees;
        _payroll = payroll;
        _declarations = declarations;
        _companies = companies;
        _self = self;
        _logos = logos;
        _clock = clock;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Form16File>> Handle(DownloadForm16Query request, CancellationToken cancellationToken)
    {
        _tenant.RequireSensitiveData(ComplianceMessages.Form16NotAvailableInSupport);
        var now = _clock.UtcNow;
        var year = request.FinancialYear ?? TaxYear.Current(now);
        // Tax is worked out by the rates from 2025-26 on; an earlier year would show the wrong tax.
        if (year < IncomeTax.FirstYear) return ApiResponse<Form16File>.Fail(ComplianceMessages.Form16YearNotSupported);

        Employee? employee;
        if (request.EmployeeId.HasValue)
        {
            employee = await _employees.GetByUuidAsync(request.EmployeeId.Value, cancellationToken);
            if (employee == null) return ApiResponse<Form16File>.Fail(EmployeeMessages.NotFound);
        }
        else
        {
            var (self, error) = await _self.ResolveAsync(cancellationToken);
            if (self == null) return ApiResponse<Form16File>.Fail(error!);
            employee = self;
        }

        var company = await _companies.GetByIdAsync(employee.CompanyId, cancellationToken);
        if (company == null || string.IsNullOrWhiteSpace(company.Tan) || string.IsNullOrWhiteSpace(company.TaxId))
        {
            return ApiResponse<Form16File>.Fail(ComplianceMessages.Form16MissingEmployerIds);
        }

        var (from, to) = TaxYear.PeriodRange(year);
        var payslips = (await _payroll.GetEmployeePayslipsForPeriodAsync(employee.Id, from, to, cancellationToken))
            .Where(p => p.PayrollRun.Status is PayrollStatus.Approved or PayrollStatus.Disbursed)
            .ToList();
        if (payslips.Count == 0) return ApiResponse<Form16File>.Fail(ComplianceMessages.Form16NoPayroll);

        var declaration = await _declarations.GetForEmployeeAsync(employee.Id, year, cancellationToken);
        var (regime, declared) = IncomeTax.For(declaration);
        // Pay and tax from the person's earlier record in another company of the organization count towards the year's tax (FR-29.4).
        var moved = (await _payroll.GetEarlierRecordPayslipsAsync(employee.Id, from, to, cancellationToken))
            .Where(p => p.PayrollRun.Status is PayrollStatus.Approved or PayrollStatus.Disbursed)
            .ToList();
        var pay = payslips.Aggregate(IncomeTax.Pay.None, (sum, p) => sum.Plus(StatutoryRules.TaxPay(p)));
        var all = moved.Aggregate(pay, (sum, p) => sum.Plus(StatutoryRules.TaxPay(p)));
        var quarters = Enumerable.Range(0, 4).Select(q =>
        {
            var inQuarter = payslips.Where(p => Quarter(p.PayrollRun.PeriodMonth) == q).ToList();
            return (inQuarter.Sum(StatutoryRules.Wages), inQuarter.Sum(p => StatutoryRules.Amount(p, StatutoryCodes.Tds)));
        }).ToList();

        var yearStart = new DateOnly(year, 4, 1);
        var yearEnd = new DateOnly(year + 1, 3, 31);
        var start = employee.HireDate > yearStart ? employee.HireDate : yearStart;
        var end = employee.TerminationDate is { } left && left < yearEnd ? left : yearEnd;
        var today = DateOnly.FromDateTime(now.ToOffset(TaxYear.India).DateTime);
        var last = payslips.Select(p => (Year: p.PayrollRun.PeriodYear, Month: p.PayrollRun.PeriodMonth)).Max();
        (int Year, int Month)? through = today <= end ? last : null;
        var paid = payslips.Where(p => p.PayrollRun.RunType == PayrollRunType.Regular)
            .Select(p => (p.PayrollRun.PeriodYear, p.PayrollRun.PeriodMonth)).ToHashSet();
        var missing = MissingMonths(year, start, through is { } t ? new DateOnly(t.Year, t.Month, 1) : end, paid);

        var data = new Form16Data(CompanyLetterhead.IssuerOf(company), $"{employee.FirstName} {employee.LastName}".Trim(), employee.EmployeeCode,
            employee.Pan, year, start, end, quarters, pay, IncomeTax.Compute(regime, all, declared),
            payslips.Sum(p => StatutoryRules.Amount(p, StatutoryCodes.Tds)),
            moved.Sum(p => StatutoryRules.Amount(p, StatutoryCodes.Tds)) + (declared?.EarlierTax ?? 0m), through, missing, declaration?.Status,
            employee.Address, company.TaxSignatoryName, company.TaxSignatoryDesignation, today);
        var logo = await _logos.LoadAsync(company.LogoFileKey, cancellationToken);
        return ApiResponse<Form16File>.Success(new Form16File(new MemoryStream(Form16Pdf.Build(data, logo)), Form16Pdf.FileName(data), "application/pdf"));
    }

    /// <summary>The months of the tax year from <paramref name="start"/> to <paramref name="end"/> without an approved regular payslip.</summary>
    public static IReadOnlyList<(int Year, int Month)> MissingMonths(int year, DateOnly start, DateOnly end, IReadOnlySet<(int Year, int Month)> paid) =>
        TaxYear.Months(year)
            .Where(m => m.Year * 12 + m.Month >= start.Year * 12 + start.Month && m.Year * 12 + m.Month <= end.Year * 12 + end.Month)
            .Where(m => !paid.Contains(m))
            .ToList();

    /// <summary>0 for April-June ... 3 for January-March.</summary>
    public static int Quarter(int month) => month >= 4 ? (month - 4) / 3 : 3;
}
