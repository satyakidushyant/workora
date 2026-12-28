using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Compliance.Common;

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
    /// True when the month has regular runs and every one is approved or paid: the company-wide run, or every branch run when the
    /// month is run branch by branch (FR-28.1).
    /// </summary>
    public static bool IsFinal(IReadOnlyCollection<PayrollRun> runs) => runs.Count > 0 && runs.All(IsFinal);

    /// <summary>
    /// Builds the month's report from its regular runs that are not cancelled (one company-wide run, or one per branch). Rows are
    /// only filled once every run is approved or paid. The run named is the first one still waiting, else the first one.
    /// </summary>
    public static StatutoryReportDto BuildReport(int month, int year, IReadOnlyCollection<PayrollRun> runs)
    {
        var final = IsFinal(runs);
        var run = runs.FirstOrDefault(r => !IsFinal(r)) ?? runs.FirstOrDefault();
        var rows = final
            ? runs.SelectMany(r => r.Payslips).Select(p => BuildRow(p, month, year))
                .OrderBy(r => r.EmployeeCode, StringComparer.OrdinalIgnoreCase).ToList()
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
            run?.Uuid,
            run?.Status,
            final,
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
        if (payslip.PaidDays is { } kept)
        {
            // Loss-of-pay days are not contribution days; a half day counts as not worked.
            paidDays = (int)Math.Floor(kept);
        }

        DateOnly? lastWorkingDay = null;
        if (employee?.TerminationDate is { } left && left.Year == year && left.Month == month)
        {
            lastWorkingDay = left;
        }

        var pfEmployee = Amount(payslip, StatutoryCodes.Pf);
        var esiEmployee = Amount(payslip, StatutoryCodes.Esi);
        var epfWages = pfEmployee > 0 ? Rupees(PfWages(payslip)) : 0m;
        var esiWages = EsiWages(payslip);
        var (epsWages, eps, difference) = pfEmployee > 0 ? EmployerPf(epfWages) : (0m, 0m, 0m);

        return new StatutoryRowDto(
            payslip.Uuid,
            employee?.Uuid ?? Guid.Empty,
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
            esiEmployee > 0 ? EmployerEsi(esiWages) : 0m,
            Amount(payslip, StatutoryCodes.Pt),
            Amount(payslip, StatutoryCodes.Tds),
            esiEmployee > 0 ? Rupees(esiWages) : 0m);
    }

    /// <summary>A payslip's salary for statutory and tax purposes: its gross without expense reimbursements.</summary>
    public static decimal Wages(Payslip payslip) =>
        payslip.GrossSalary - Amount(payslip, PayrollAdjustments.ReimbursementCode);

    /// <summary>A payslip's pay as income tax counts it.</summary>
    public static IncomeTax.Pay TaxPay(Payslip payslip) => new(
        Wages(payslip),
        Amount(payslip, IncomeTax.BasicCode),
        Amount(payslip, IncomeTax.HraCode),
        Amount(payslip, ProfessionalTax.Code),
        payslip.NonTaxablePay ?? 0m);

    /// <summary>PF (EPF) wages kept when the payslip was calculated; the basic on payslips from before they were kept.</summary>
    public static decimal PfWages(Payslip payslip) => payslip.PfWages ?? Amount(payslip, PayrollCalculator.BasicCode);

    /// <summary>ESI wages kept when the payslip was calculated; gross less reimbursements on payslips from before they were kept.</summary>
    public static decimal EsiWages(Payslip payslip) => payslip.EsiWages ?? Wages(payslip);

    /// <summary>Sums a payslip's lines with the given code.</summary>
    public static decimal Amount(Payslip payslip, string code) =>
        payslip.Items.Where(i => string.Equals(i.ComponentCode, code, StringComparison.OrdinalIgnoreCase)).Sum(i => i.Amount);
}
