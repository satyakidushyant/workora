using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Salary structure line codes that mark statutory deductions.
/// </summary>
public static class StatutoryCodes
{
    /// <summary>Employee provident fund contribution.</summary>
    public const string Pf = "PF";

    /// <summary>Employee state insurance contribution.</summary>
    public const string Esi = "ESI";

    /// <summary>Professional tax.</summary>
    public const string Pt = "PT";

    /// <summary>Income tax deducted at source.</summary>
    public const string Tds = "TDS";
}

/// <summary>
/// Employer contribution rates and the monthly statutory report built from a payroll run.
/// </summary>
public static class StatutoryRules
{
    /// <summary>Monthly wage ceiling for pension (EPS) contributions.</summary>
    public const decimal EpsWageCeiling = 15000m;

    /// <summary>Share of EPF wages the employer pays into the pension scheme.</summary>
    public const decimal EpsRate = 0.0833m;

    /// <summary>Total employer PF rate on EPF wages.</summary>
    public const decimal EmployerPfRate = 0.12m;

    /// <summary>Employer ESI rate on gross wages.</summary>
    public const decimal EmployerEsiRate = 0.0325m;

    /// <summary>Rounds to whole rupees, halves away from zero, as the portals expect.</summary>
    public static decimal Rupees(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Employer PF split for the given EPF wages: the pension (EPS) part and the rest that goes to EPF.
    /// </summary>
    public static (decimal EpsWages, decimal Eps, decimal Difference) EmployerPf(decimal epfWages)
    {
        var wages = Rupees(Math.Max(0, epfWages));
        var epsWages = Math.Min(wages, EpsWageCeiling);
        var eps = Rupees(epsWages * EpsRate);
        var total = Rupees(wages * EmployerPfRate);
        return (epsWages, eps, Math.Max(0, total - eps));
    }

    /// <summary>Employer ESI on the given gross wages.</summary>
    public static decimal EmployerEsi(decimal grossWages) => Rupees(Math.Max(0, grossWages) * EmployerEsiRate);

    /// <summary>True when the run is approved or paid, so its figures are final.</summary>
    public static bool IsFinal(PayrollRun? run) => run?.Status is PayrollStatus.Approved or PayrollStatus.Disbursed;

    /// <summary>
    /// Builds the month's report. Rows are only filled from an approved or paid run.
    /// </summary>
    public static StatutoryReportDto BuildReport(int month, int year, PayrollRun? run)
    {
        var rows = IsFinal(run)
            ? run!.Payslips.Select(p => BuildRow(p, month, year)).OrderBy(r => r.EmployeeCode, StringComparer.OrdinalIgnoreCase).ToList()
            : new List<StatutoryRowDto>();

        var pfEmployee = rows.Sum(r => r.PfEmployee);
        var eps = rows.Sum(r => r.PfEmployerEps);
        var difference = rows.Sum(r => r.PfEmployerDifference);
        var esiEmployee = rows.Sum(r => r.EsiEmployee);
        var esiEmployer = rows.Sum(r => r.EsiEmployer);
        var pt = rows.Sum(r => r.ProfessionalTax);
        var tds = rows.Sum(r => r.Tds);

        return new StatutoryReportDto(
            month,
            year,
            run?.Id,
            run?.Status,
            IsFinal(run),
            rows.Count,
            rows.Count(r => r.PfEmployee > 0),
            rows.Count(r => r.EsiEmployee > 0),
            pfEmployee,
            eps,
            difference,
            esiEmployee,
            esiEmployer,
            pt,
            tds,
            pfEmployee + eps + difference + esiEmployee + esiEmployer + pt + tds,
            rows.Count(r => r.PfEmployee > 0 && r.Uan == null),
            rows.Count(r => r.EsiEmployee > 0 && r.EsicNumber == null),
            rows.Count(r => r.Tds > 0 && r.Pan == null),
            rows);
    }

    /// <summary>
    /// Works out one payslip's statutory figures.
    /// </summary>
    public static StatutoryRowDto BuildRow(Payslip payslip, int month, int year)
    {
        var employee = payslip.Employee;
        var (paidDays, daysInMonth) = employee != null
            ? PayrollCalculator.PaidDays(year, month, employee.HireDate, employee.TerminationDate)
            : (DateTime.DaysInMonth(year, month), DateTime.DaysInMonth(year, month));

        DateOnly? lastWorkingDay = null;
        if (employee?.TerminationDate is { } left && left.Year == year && left.Month == month)
        {
            lastWorkingDay = left;
        }

        var pfEmployee = Amount(payslip, StatutoryCodes.Pf);
        var esiEmployee = Amount(payslip, StatutoryCodes.Esi);
        var epfWages = pfEmployee > 0 ? Rupees(Amount(payslip, PayrollCalculator.BasicCode)) : 0m;
        var (epsWages, eps, difference) = pfEmployee > 0 ? EmployerPf(epfWages) : (0m, 0m, 0m);

        return new StatutoryRowDto(
            payslip.Id,
            payslip.EmployeeId,
            payslip.EmployeeCode,
            payslip.EmployeeName,
            employee?.Pan,
            employee?.Uan,
            employee?.EsicNumber,
            paidDays,
            daysInMonth,
            lastWorkingDay,
            Wages(payslip),
            epfWages,
            epsWages,
            pfEmployee,
            eps,
            difference,
            esiEmployee,
            esiEmployee > 0 ? EmployerEsi(Wages(payslip)) : 0m,
            Amount(payslip, StatutoryCodes.Pt),
            Amount(payslip, StatutoryCodes.Tds));
    }

    /// <summary>A payslip's salary for statutory and tax purposes: its gross without expense reimbursements.</summary>
    public static decimal Wages(Payslip payslip) =>
        payslip.GrossSalary - Amount(payslip, PayrollAdjustments.ReimbursementCode);

    /// <summary>Sums a payslip's lines with the given code.</summary>
    public static decimal Amount(Payslip payslip, string code) =>
        payslip.Items.Where(i => string.Equals(i.ComponentCode, code, StringComparison.OrdinalIgnoreCase)).Sum(i => i.Amount);
}
