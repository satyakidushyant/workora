namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// Payroll figures of approved and paid runs: payslips, gross, deductions and net pay, the employer's PF and ESI, and the cost (gross plus the
/// employer's PF and ESI).
/// </summary>
public sealed record ConsolidatedFiguresDto(int Payslips, decimal Gross, decimal Deductions, decimal Net, decimal EmployerPf, decimal EmployerEsi,
    decimal Cost)
{
    /// <summary>No payroll.</summary>
    public static readonly ConsolidatedFiguresDto Zero = new(0, 0m, 0m, 0m, 0m, 0m, 0m);

    /// <summary>Adds two sets of figures.</summary>
    public static ConsolidatedFiguresDto operator +(ConsolidatedFiguresDto a, ConsolidatedFiguresDto b) =>
        new(a.Payslips + b.Payslips, a.Gross + b.Gross, a.Deductions + b.Deductions, a.Net + b.Net, a.EmployerPf + b.EmployerPf,
            a.EmployerEsi + b.EmployerEsi, a.Cost + b.Cost);
}

/// <summary>
/// A company's payroll for a month: figures of its approved and paid runs, whether an off-cycle run is among them, and how many runs are not
/// approved yet (not in the figures).
/// </summary>
public sealed record ConsolidatedCellDto(Guid CompanyId, ConsolidatedFiguresDto Figures, bool HasOffCycle, int PendingRuns);

/// <summary>A month across the companies, with its total.</summary>
public sealed record ConsolidatedMonthDto(string Month, IReadOnlyList<ConsolidatedCellDto> Companies, ConsolidatedFiguresDto Total, int PendingRuns);

/// <summary>A company's total over the months.</summary>
public sealed record ConsolidatedCompanyDto(Guid Id, string Name, ConsolidatedFiguresDto Total, int PendingRuns);

/// <summary>The consolidated payroll view (FR-28.8): every company the caller may see, month by month, read-only.</summary>
public sealed record ConsolidatedPayrollDto(string From, string To, IReadOnlyList<ConsolidatedCompanyDto> Companies,
    IReadOnlyList<ConsolidatedMonthDto> Months, ConsolidatedFiguresDto Total, int PendingRuns);
