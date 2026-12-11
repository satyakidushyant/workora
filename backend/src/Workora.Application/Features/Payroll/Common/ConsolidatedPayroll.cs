using System.Globalization;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Adds up payroll across companies and months (FR-28.8). Only approved and paid runs count; draft and calculated runs are counted as pending.
/// The employer's PF and ESI are worked out per payslip by the same rules as the statutory returns.
/// </summary>
public static class ConsolidatedPayroll
{
    private static readonly TimeSpan India = TimeSpan.FromHours(5.5);

    /// <summary>The line codes read from payslips.</summary>
    public static readonly ConsolidatedPayslipCodes Codes =
        new(PayrollCalculator.BasicCode, PayrollAdjustments.ReimbursementCode, StatutoryCodes.Pf, StatutoryCodes.Esi);

    /// <summary>Reads a yyyy-MM month; null when it is not one.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The first day of the month, or null.</returns>
    public static DateOnly? ParseMonth(string? value) =>
        DateOnly.TryParseExact(value?.Trim(), ConsolidatedPayrollLimits.MonthFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            && month.Year is >= 2000 and <= 2100 ? month : null;

    /// <summary>How many months from one to another, both counted (1 for the same month, 0 or less when backwards).</summary>
    public static int MonthsBetween(DateOnly from, DateOnly to) => (to.Year - from.Year) * 12 + to.Month - from.Month + 1;

    /// <summary>The months asked for, or the current financial year up to the current month (India time).</summary>
    /// <param name="from">The first month asked for.</param>
    /// <param name="to">The last month asked for.</param>
    /// <param name="now">Now.</param>
    /// <returns>The first and last month.</returns>
    public static (DateOnly From, DateOnly To) Range(string? from, string? to, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.ToOffset(India).DateTime);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var last = ParseMonth(to) ?? thisMonth;
        var start = ConsolidatedPayrollLimits.FinancialYearStartMonth;
        var first = ParseMonth(from) ?? new DateOnly(last.Month >= start ? last.Year : last.Year - 1, start, 1);
        return (first, last);
    }

    /// <summary>The month key used by the reader: year * 100 + month.</summary>
    public static int Key(DateOnly month) => month.Year * 100 + month.Month;

    /// <summary>What one payslip adds: its totals, the employer's PF (when the employee paid PF) and ESI (when the employee paid ESI).</summary>
    /// <param name="p">The payslip.</param>
    /// <returns>The figures.</returns>
    public static ConsolidatedFiguresDto Figures(ConsolidatedPayslipRow p)
    {
        var employerPf = 0m;
        if (p.PfEmployee > 0)
        {
            var (_, eps, difference) = StatutoryRules.EmployerPf(StatutoryRules.Rupees(p.PfWages ?? p.Basic));
            employerPf = eps + difference;
        }

        var employerEsi = p.EsiEmployee > 0 ? StatutoryRules.EmployerEsi(p.EsiWages ?? p.Gross - p.Reimbursement) : 0m;
        return new ConsolidatedFiguresDto(1, p.Gross, p.Deductions, p.Net, employerPf, employerEsi, p.Gross + employerPf + employerEsi);
    }

    /// <summary>Builds the view: every month of the range for every company, with zero where there was no payroll.</summary>
    /// <param name="companies">The companies, in the order shown.</param>
    /// <param name="runs">Their runs in the range, not cancelled.</param>
    /// <param name="payslips">The payslips of the approved and paid runs.</param>
    /// <param name="from">The first month.</param>
    /// <param name="to">The last month.</param>
    /// <returns>The view.</returns>
    public static ConsolidatedPayrollDto Build(IReadOnlyList<ConsolidatedCompanyRow> companies, IReadOnlyList<ConsolidatedRunRow> runs,
        IReadOnlyList<ConsolidatedPayslipRow> payslips, DateOnly from, DateOnly to)
    {
        var shown = companies.Select(c => c.Id).ToHashSet();
        var runById = runs.Where(r => shown.Contains(r.CompanyId)).ToDictionary(r => r.Id);
        var byRun = payslips.Where(p => runById.TryGetValue(p.PayrollRunId, out var r) && IsFinal(r))
            .GroupBy(p => p.PayrollRunId)
            .ToDictionary(g => g.Key, g => g.Aggregate(ConsolidatedFiguresDto.Zero, (sum, p) => sum + Figures(p)));

        var months = new List<ConsolidatedMonthDto>();
        for (var month = from; month <= to; month = month.AddMonths(1))
        {
            var cells = companies.Select(c =>
            {
                var mine = runById.Values.Where(r => r.CompanyId == c.Id && r.PeriodYear == month.Year && r.PeriodMonth == month.Month).ToList();
                var figures = mine.Where(IsFinal).Aggregate(ConsolidatedFiguresDto.Zero, (sum, r) => sum + byRun.GetValueOrDefault(r.Id, ConsolidatedFiguresDto.Zero));
                return new ConsolidatedCellDto(c.Uuid, figures, mine.Any(r => IsFinal(r) && r.RunType == PayrollRunType.OffCycle), mine.Count(r => !IsFinal(r)));
            }).ToList();
            months.Add(new ConsolidatedMonthDto(month.ToString(ConsolidatedPayrollLimits.MonthFormat, CultureInfo.InvariantCulture), cells,
                cells.Aggregate(ConsolidatedFiguresDto.Zero, (sum, c) => sum + c.Figures), cells.Sum(c => c.PendingRuns)));
        }

        var companyDtos = companies.Select(c =>
        {
            var cells = months.Select(m => m.Companies.First(x => x.CompanyId == c.Uuid)).ToList();
            return new ConsolidatedCompanyDto(c.Uuid, c.Name, cells.Aggregate(ConsolidatedFiguresDto.Zero, (sum, x) => sum + x.Figures), cells.Sum(x => x.PendingRuns));
        }).ToList();

        return new ConsolidatedPayrollDto(from.ToString(ConsolidatedPayrollLimits.MonthFormat, CultureInfo.InvariantCulture),
            to.ToString(ConsolidatedPayrollLimits.MonthFormat, CultureInfo.InvariantCulture), companyDtos, months,
            months.Aggregate(ConsolidatedFiguresDto.Zero, (sum, m) => sum + m.Total), months.Sum(m => m.PendingRuns));
    }

    private static bool IsFinal(ConsolidatedRunRow r) => r.Status is PayrollStatus.Approved or PayrollStatus.Disbursed;
}
