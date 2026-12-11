using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>A company in the consolidated payroll view, with its uuid (the only id the API shows, FR-AC.17).</summary>
public sealed record ConsolidatedCompanyRow(int Id, string Name, Guid Uuid);

/// <summary>A payroll run of a company and month.</summary>
public sealed record ConsolidatedRunRow(int Id, int CompanyId, int PeriodYear, int PeriodMonth, PayrollStatus Status, PayrollRunType RunType);

/// <summary>What a payslip adds to the payroll cost: its totals, the wages kept for PF and ESI, and the lines the employer shares are worked out from.</summary>
public sealed record ConsolidatedPayslipRow(int PayrollRunId, decimal Gross, decimal Deductions, decimal Net, decimal? PfWages, decimal? EsiWages,
    decimal Basic, decimal Reimbursement, decimal PfEmployee, decimal EsiEmployee);

/// <summary>The line codes the consolidated payroll view reads from payslips.</summary>
public sealed record ConsolidatedPayslipCodes(string Basic, string Reimbursement, string Pf, string Esi);

/// <summary>Reads payroll of several companies of the caller's tenant for the consolidated payroll view (FR-28.8).</summary>
public interface IConsolidatedPayrollReader
{
    /// <summary>The companies, by id.</summary>
    /// <param name="companyIds">The companies.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The companies found, by name.</returns>
    Task<IReadOnlyList<ConsolidatedCompanyRow>> CompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken = default);

    /// <summary>The runs of the companies from one month to another (inclusive), not cancelled.</summary>
    /// <param name="companyIds">The companies.</param>
    /// <param name="fromKey">The first month as <c>year * 100 + month</c>.</param>
    /// <param name="toKey">The last month as <c>year * 100 + month</c>.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The runs.</returns>
    Task<IReadOnlyList<ConsolidatedRunRow>> RunsAsync(IReadOnlyCollection<int> companyIds, int fromKey, int toKey, CancellationToken cancellationToken = default);

    /// <summary>The payslips of the runs, summed per payslip.</summary>
    /// <param name="runIds">The runs.</param>
    /// <param name="codes">The line codes to sum.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>One row per payslip.</returns>
    Task<IReadOnlyList<ConsolidatedPayslipRow>> PayslipsAsync(IReadOnlyCollection<int> runIds, ConsolidatedPayslipCodes codes,
        CancellationToken cancellationToken = default);
}
