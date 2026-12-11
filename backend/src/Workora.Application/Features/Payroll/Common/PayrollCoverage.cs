using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>Works out how a company's month is covered by regular payroll runs (FR-28.1).</summary>
public static class PayrollCoverage
{
    /// <summary>Builds the coverage of a month.</summary>
    /// <param name="companyId">The company.</param>
    /// <param name="year">The year.</param>
    /// <param name="month">The month (1-12).</param>
    /// <param name="runs">The company's regular runs of the month (cancelled ones are ignored).</param>
    /// <param name="branches">The company's branches.</param>
    /// <param name="employees">The company's employees; only those employed in the month are counted.</param>
    /// <returns>The coverage.</returns>
    public static PayrollCoverageDto Build(int companyId, int year, int month, IEnumerable<PayrollRun> runs, IEnumerable<Branch> branches,
        IEnumerable<Employee> employees)
    {
        var live = PayrollRunScope.Live(runs);
        var whole = live.Where(r => r.IsCompanyWide).MinBy(r => r.Id);
        var byBranch = live.Where(r => !r.IsCompanyWide).GroupBy(r => r.BranchId!.Value).ToDictionary(g => g.Key, g => g.MinBy(r => r.Id)!);
        var people = PayrollRunScope.Members(employees, companyId, null).Where(e => PayrollRunScope.EmployedIn(e, year, month)).ToList();

        var shown = branches.Where(b => b.CompanyId == companyId && (b.IsActive || byBranch.ContainsKey(b.Id)))
            .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var shownIds = shown.Select(b => b.Id).ToHashSet();
        var rows = shown.Select(b => new PayrollCoverageBranchDto(b.Uuid, b.Name, people.Count(e => e.BranchId == b.Id),
            byBranch.TryGetValue(b.Id, out var run) ? PayrollCoverageRunDto.From(run) : null)).ToList();

        var mode = whole != null ? PayrollRunLimits.ModeCompany : byBranch.Count > 0 ? PayrollRunLimits.ModeBranches : PayrollRunLimits.ModeNone;
        return new PayrollCoverageDto(year, month, mode, whole == null ? null : PayrollCoverageRunDto.From(whole), rows,
            people.Count(e => !shownIds.Contains(e.BranchId)));
    }
}
