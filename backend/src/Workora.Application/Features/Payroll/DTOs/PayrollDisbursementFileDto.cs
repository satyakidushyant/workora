namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>
/// The bank transfer list of an approved or paid payroll run: one row per payslip with the employee's primary bank account.
/// </summary>
public class PayrollDisbursementFileDto
{
    /// <summary>The payroll run id.</summary>
    public int PayrollRunId { get; set; }

    /// <summary>The payroll month (1-12).</summary>
    public int PeriodMonth { get; set; }

    /// <summary>The payroll year.</summary>
    public int PeriodYear { get; set; }

    /// <summary>The total net pay of the run.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Payslips whose employee has no bank account on file.</summary>
    public int MissingBankDetails { get; set; }

    /// <summary>One row per payslip.</summary>
    public IReadOnlyList<PayrollDisbursementRowDto> Rows { get; set; } = [];
}

/// <summary>
/// One bank transfer.
/// </summary>
public record PayrollDisbursementRowDto(
    string EmployeeCode,
    string EmployeeName,
    decimal Amount,
    string? AccountHolderName,
    string? BankName,
    string? AccountNumber,
    string? BranchCode);
