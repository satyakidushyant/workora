using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

/// <summary>
/// Handler for <see cref="ExportStatutoryReturnQuery"/>.
/// </summary>
public class ExportStatutoryReturnQueryHandler : IRequestHandler<ExportStatutoryReturnQuery, ApiResponse<StatutoryExportFileDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICompanyRepository _companies;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public ExportStatutoryReturnQueryHandler(IPayrollRepository payrollRepository, ITenantContext tenantContext, ICompanyRepository companies, IEntityIdResolver ids)
    {
        _ids = ids;
        _companies = companies;
        _payrollRepository = payrollRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<StatutoryExportFileDto>> Handle(ExportStatutoryReturnQuery request, CancellationToken cancellationToken)
    {
        var companyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;

        // Each return is filed under the company's own registration (FR-29.6).
        var company = await _companies.GetByIdAsync(companyId, cancellationToken);
        var (registration, missing) = request.Kind switch
        {
            StatutoryReturnKind.EpfEcr => (company?.PfEstablishmentCode, ComplianceMessages.MissingPfEstablishmentCode),
            StatutoryReturnKind.EsicMonthly => (company?.EsicEmployerCode, ComplianceMessages.MissingEsicEmployerCode),
            _ => (company?.PtRegistrationNumber, ComplianceMessages.MissingPtRegistration)
        };
        if (string.IsNullOrWhiteSpace(registration))
        {
            return Fail(missing);
        }

        var runs = await _payrollRepository.GetForStatutoryAsync(companyId, request.Month, request.Year, cancellationToken);
        if (!StatutoryRules.IsFinal(runs))
        {
            return Fail(ComplianceMessages.StatutoryPayrollNotApproved);
        }

        var report = StatutoryRules.BuildReport(request.Month, request.Year, runs);
        return request.Kind switch
        {
            StatutoryReturnKind.EpfEcr => BuildEcr(report, registration),
            StatutoryReturnKind.EsicMonthly => BuildEsic(report, registration),
            _ => BuildPt(report, registration)
        };
    }

    /// <summary>
    /// EPF ECR 2.0 text: one line per member, fields joined with #~#.
    /// </summary>
    public static ApiResponse<StatutoryExportFileDto> BuildEcr(StatutoryReportDto report, string? registration = null)
    {
        var members = report.Rows.Where(r => r.PfEmployee > 0).ToList();
        if (members.Count == 0)
        {
            return Fail(ComplianceMessages.StatutoryNothingToFile);
        }

        var missing = members.Where(r => r.Uan == null).Select(r => r.EmployeeCode).ToList();
        if (missing.Count > 0)
        {
            return Fail(ComplianceMessages.StatutoryMissingUan, missing);
        }

        var sb = new StringBuilder();
        foreach (var r in members)
        {
            var fields = new[]
            {
                r.Uan!,
                CleanName(r.EmployeeName, allowDot: true),
                Whole(r.GrossWages),
                Whole(r.EpfWages),
                Whole(r.EpsWages),
                Whole(r.EpsWages),
                Whole(r.PfEmployee),
                Whole(r.PfEmployerEps),
                Whole(r.PfEmployerDifference),
                (r.DaysInMonth - r.PaidDays).ToString(CultureInfo.InvariantCulture),
                "0"
            };
            sb.Append(string.Join("#~#", fields)).Append('\n');
        }

        return File($"EPF_ECR_{Tag(registration)}{report.Year}_{report.Month:D2}.txt", ContentTypes.PlainText, sb.ToString(), ComplianceMessages.EpfEcrGenerated);
    }

    /// <summary>
    /// ESIC monthly contribution upload, in the column order of the portal's template.
    /// </summary>
    public static ApiResponse<StatutoryExportFileDto> BuildEsic(StatutoryReportDto report, string? registration = null)
    {
        var members = report.Rows.Where(r => r.EsiEmployee > 0).ToList();
        if (members.Count == 0)
        {
            return Fail(ComplianceMessages.StatutoryNothingToFile);
        }

        var missing = members.Where(r => r.EsicNumber == null).Select(r => r.EmployeeCode).ToList();
        if (missing.Count > 0)
        {
            return Fail(ComplianceMessages.StatutoryMissingEsicNumber, missing);
        }

        var sb = new StringBuilder();
        sb.Append("IP Number,IP Name,No of Days for which wages paid/payable during the month,Total Monthly Wages,Reason Code for Zero workings days,Last Working Day\n");
        foreach (var r in members)
        {
            // Reason code 2 is "left service"; 0 is used for everyone else.
            var reason = r.LastWorkingDay.HasValue ? "2" : "0";
            var lastDay = r.LastWorkingDay?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty;
            sb.Append(string.Join(",", Csv(r.EsicNumber!), Csv(CleanName(r.EmployeeName, allowDot: false)),
                r.PaidDays.ToString(CultureInfo.InvariantCulture), Whole(r.EsiWages), reason, lastDay)).Append('\n');
        }

        return File($"ESIC_{Tag(registration)}{report.Year}_{report.Month:D2}.csv", ContentTypes.Csv, sb.ToString(), ComplianceMessages.EsicReturnGenerated);
    }

    /// <summary>
    /// Professional tax register: who had PT deducted and how much.
    /// </summary>
    public static ApiResponse<StatutoryExportFileDto> BuildPt(StatutoryReportDto report, string? registration = null)
    {
        var rows = report.Rows.Where(r => r.ProfessionalTax > 0).ToList();
        if (rows.Count == 0)
        {
            return Fail(ComplianceMessages.StatutoryNothingToFile);
        }

        var sb = new StringBuilder();
        sb.Append("Employee Code,Employee Name,PAN,Gross Wages,Professional Tax\n");
        foreach (var r in rows)
        {
            sb.Append(string.Join(",", Csv(r.EmployeeCode), Csv(r.EmployeeName), Csv(r.Pan ?? string.Empty),
                Money(r.GrossWages), Money(r.ProfessionalTax))).Append('\n');
        }

        sb.Append(string.Join(",", "Total", string.Empty, string.Empty, Money(rows.Sum(r => r.GrossWages)), Money(rows.Sum(r => r.ProfessionalTax)))).Append('\n');
        return File($"PT_{Tag(registration)}{report.Year}_{report.Month:D2}.csv", ContentTypes.Csv, sb.ToString(), ComplianceMessages.PtReturnGenerated);
    }

    /// <summary>The registration as part of a file name ("MHPUN0012345000_"), or nothing.</summary>
    private static string Tag(string? registration)
    {
        var clean = Regex.Replace(registration ?? string.Empty, "[^A-Za-z0-9]", string.Empty).ToUpperInvariant();
        return clean.Length == 0 ? string.Empty : clean + "_";
    }

    private static string Whole(decimal value) => StatutoryRules.Rupees(value).ToString("0", CultureInfo.InvariantCulture);

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string CleanName(string name, bool allowDot)
    {
        var pattern = allowDot ? "[^A-Za-z .]" : "[^A-Za-z ]";
        var cleaned = Regex.Replace(name, pattern, " ");
        return Regex.Replace(cleaned, "\\s+", " ").Trim().ToUpperInvariant();
    }

    private static string Csv(string value)
    {
        var safe = value.Length > 0 && "=+-@".Contains(value[0]) ? "'" + value : value;
        return safe.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + safe.Replace("\"", "\"\"") + "\"" : safe;
    }

    private static ApiResponse<StatutoryExportFileDto> File(string name, string contentType, string content, string message) =>
        ApiResponse<StatutoryExportFileDto>.Success(
            new StatutoryExportFileDto(name, contentType, Convert.ToBase64String(Encoding.UTF8.GetBytes(content))),
            message);

    private static ApiResponse<StatutoryExportFileDto> Fail(string message, IReadOnlyList<string>? employeeCodes = null)
    {
        var text = message;
        if (employeeCodes is { Count: > 0 })
        {
            text += " Employees: " + string.Join(", ", employeeCodes) + ".";
        }

        return ApiResponse<StatutoryExportFileDto>.Fail(text);
    }
}
