using System.Globalization;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Who a regular run pays and which runs a month may have (FR-28.1): in a month a company runs payroll either as one company-wide
/// regular run or as one regular run per branch, never both. Cancelled and off-cycle runs do not count. Callers hold the payroll
/// month lock while they check, so two runs of one month cannot be made at the same time.
/// </summary>
public static class PayrollRunScope
{
    /// <summary>The month as written in messages, for example "December 2026".</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <returns>The month's name.</returns>
    public static string MonthName(int year, int month) =>
        new DateOnly(year, month, 1).ToString(PayrollRunLimits.MonthNameFormat, CultureInfo.InvariantCulture);

    /// <summary>
    /// The employees a run of <paramref name="companyId"/> for <paramref name="branchId"/> may pay: everyone of the company for a
    /// company-wide run, only the branch's people for a branch run. Whether they worked in the month is checked by the caller.
    /// </summary>
    /// <param name="employees">Candidate employees.</param>
    /// <param name="companyId">The run's company.</param>
    /// <param name="branchId">The run's branch, or null for the whole company.</param>
    /// <returns>The employees the run covers.</returns>
    public static IEnumerable<Employee> Members(IEnumerable<Employee> employees, int companyId, int? branchId) =>
        employees.Where(e => e.CompanyId == companyId && (branchId == null || e.BranchId == branchId));

    /// <summary>Whether the employee was employed on at least one day of the month.</summary>
    /// <param name="employee">The employee.</param>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <returns>True when the month's payroll pays them.</returns>
    public static bool EmployedIn(Employee employee, int year, int month) =>
        PayrollCalculator.PaidDays(year, month, employee.HireDate, employee.TerminationDate).PaidDays > 0;

    /// <summary>The month's regular runs that count: not cancelled, and not the run being checked.</summary>
    /// <param name="runs">The month's regular runs.</param>
    /// <param name="exceptRunId">A run to leave out (the one being calculated again), if any.</param>
    /// <returns>The live runs.</returns>
    public static IReadOnlyList<PayrollRun> Live(IEnumerable<PayrollRun> runs, int? exceptRunId = null) =>
        runs.Where(r => r.RunType == PayrollRunType.Regular && r.Status != PayrollStatus.Cancelled && r.Id != exceptRunId).ToList();

    /// <summary>
    /// Why a regular run for <paramref name="branchId"/> cannot be made or calculated again in the month, or null when it can.
    /// </summary>
    /// <param name="runs">The month's regular runs (cancelled ones are ignored).</param>
    /// <param name="branchId">The branch asked for, or null for the whole company.</param>
    /// <param name="branchName">The branch's name, for the message.</param>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="exceptRunId">The run being calculated again, which does not clash with itself.</param>
    /// <returns>The reason, or null.</returns>
    public static string? Conflict(IEnumerable<PayrollRun> runs, int? branchId, string? branchName, int year, int month, int? exceptRunId = null)
    {
        var live = Live(runs, exceptRunId);
        var name = MonthName(year, month);
        var whole = live.FirstOrDefault(r => r.IsCompanyWide);

        if (branchId == null)
        {
            if (whole != null)
            {
                return whole.Status switch
                {
                    PayrollStatus.Disbursed => PayrollMessages.PayrollForThisMonthHasAlready,
                    PayrollStatus.Approved => PayrollMessages.PayrollForThisMonthIsAlready,
                    _ => string.Format(PayrollMessages.MonthRunForCompanyFormat, name)
                };
            }

            var branches = BranchNames(live);
            return branches.Count > 0
                ? string.Format(PayrollMessages.MonthRunByBranchesFormat, name, string.Join(PayrollRunLimits.NameSeparator, branches))
                : null;
        }

        if (whole != null)
        {
            return string.Format(PayrollMessages.MonthRunForCompanyNotBranchFormat, name, branchName);
        }

        return live.Any(r => r.BranchId == branchId)
            ? string.Format(PayrollMessages.BranchAlreadyRunFormat, name, branchName)
            : null;
    }

    /// <summary>The names of the branches the runs pay, in alphabetical order.</summary>
    /// <param name="runs">The runs.</param>
    /// <returns>The branch names.</returns>
    public static IReadOnlyList<string> BranchNames(IEnumerable<PayrollRun> runs) =>
        runs.Where(r => !r.IsCompanyWide)
            .Select(r => r.Branch?.Name ?? r.BranchId!.Value.ToString(CultureInfo.InvariantCulture))
            .Distinct()
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
