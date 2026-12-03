using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Individual employee monthly compensation payslip.
/// </summary>
public class Payslip : TenantAuditableEntity
{
    /// <summary>
    /// Foreign key identifier for the parent payroll run.
    /// </summary>
    public int PayrollRunId { get; private set; }

    /// <summary>
    /// Navigation property to the payroll run.
    /// </summary>
    public PayrollRun PayrollRun { get; private set; } = null!;

    /// <summary>
    /// Foreign key identifier for the employee.
    /// </summary>
    public int EmployeeId { get; private set; }

    /// <summary>
    /// Navigation property to the employee.
    /// </summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>
    /// Employee unique sequential code.
    /// </summary>
    public string EmployeeCode { get; private set; } = null!;

    /// <summary>
    /// Full employee legal name at time of calculation.
    /// </summary>
    public string EmployeeName { get; private set; } = null!;

    /// <summary>
    /// Total gross earnings before deductions.
    /// </summary>
    public decimal GrossSalary { get; private set; }

    /// <summary>
    /// Total deductions subtracted from earnings.
    /// </summary>
    public decimal TotalDeductions { get; private set; }

    /// <summary>
    /// Net pay amount payable to employee.
    /// </summary>
    public decimal NetSalary { get; private set; }

    /// <summary>
    /// Payment disbursement status.
    /// </summary>
    public PaymentStatus PaymentStatus { get; private set; } = PaymentStatus.Pending;

    /// <summary>
    /// Timestamp when payment disbursement was finalized.
    /// </summary>
    public DateTimeOffset? PaymentDate { get; private set; }

    private readonly List<PayslipItem> _items = new();
    /// <summary>
    /// Collection of itemized earnings and deductions.
    /// </summary>
    public IReadOnlyCollection<PayslipItem> Items => _items.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Payslip() { }

    /// <summary>
    /// Creates a new Payslip instance.
    /// </summary>
    public static Payslip Create(
        int payrollRunId,
        int employeeId,
        string employeeCode,
        string employeeName,
        decimal grossSalary,
        decimal totalDeductions,
        decimal netSalary,
        IEnumerable<PayslipItem> items)
    {
        var payslip = new Payslip
        {
            PayrollRunId = payrollRunId,
            EmployeeId = employeeId,
            EmployeeCode = employeeCode,
            EmployeeName = employeeName,
            GrossSalary = grossSalary,
            TotalDeductions = totalDeductions,
            NetSalary = netSalary,
            PaymentStatus = PaymentStatus.Pending,
            IsActive = true
        };

        payslip._items.AddRange(items);
        return payslip;
    }

    /// <summary>
    /// Marks the payslip as paid upon disbursement.
    /// </summary>
    public void MarkAsPaid(DateTimeOffset paymentDate)
    {
        PaymentStatus = PaymentStatus.Paid;
        PaymentDate = paymentDate;
    }
}
