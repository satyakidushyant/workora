using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// What an approved salary revision adds to a month already paid at the old salary. It is paid as an earning by the
/// next regular payroll run, which records itself here; cancelling that run makes it payable again.
/// </summary>
public class SalaryArrear : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Row version (PostgreSQL <c>xmin</c>); payroll cannot settle it while someone else changes it (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>The company the employee works for.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The employee owed it.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>The revision it comes from.</summary>
    public int SalaryRevisionId { get; private set; }

    /// <summary>The year of the month paid at the old salary.</summary>
    public int PeriodYear { get; private set; }

    /// <summary>The month (1 to 12) paid at the old salary.</summary>
    public int PeriodMonth { get; private set; }

    /// <summary>The days paid that month (after loss of pay).</summary>
    public decimal PaidDays { get; private set; }

    /// <summary>The salary earnings of the month at the old salary.</summary>
    public decimal PaidGross { get; private set; }

    /// <summary>The salary earnings of the month at the revised salary.</summary>
    public decimal RevisedGross { get; private set; }

    /// <summary>What is owed: the revised less the paid earnings.</summary>
    public decimal Amount { get; private set; }

    /// <summary>When the revision was approved; payroll for a month ending after this pays it.</summary>
    public DateTimeOffset ApprovedAt { get; private set; }

    /// <summary>The payroll run that paid it, once paid.</summary>
    public int? PayrollRunId { get; private set; }

    /// <summary>The month as year × 12 + month.</summary>
    public int Period => PeriodYear * 12 + PeriodMonth;

    private SalaryArrear() { }

    /// <summary>The arrears of one month.</summary>
    public static SalaryArrear Create(int companyId, int employeeId, int year, int month, decimal paidDays, decimal paidGross, decimal revisedGross,
        DateTimeOffset approvedAt) => new()
    {
        CompanyId = companyId,
        EmployeeId = employeeId,
        PeriodYear = year,
        PeriodMonth = month,
        PaidDays = paidDays,
        PaidGross = paidGross,
        RevisedGross = revisedGross,
        Amount = revisedGross - paidGross,
        ApprovedAt = approvedAt,
        IsActive = true
    };

    /// <summary>Records the run that paid it.</summary>
    public void MarkAsPaid(int payrollRunId) => PayrollRunId = payrollRunId;

    /// <summary>The paying run was cancelled: it is owed again.</summary>
    public void UndoPayment() => PayrollRunId = null;
}
