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
    /// <summary>
    /// Days paid in the month (days employed less loss-of-pay days); null on payslips calculated before it was kept.
    /// </summary>
    public decimal? PaidDays { get; private set; }

    /// <summary>
    /// Loss-of-pay days: working days of unpaid leave and days marked absent (a half day counts 0.5).
    /// </summary>
    public decimal? LopDays { get; private set; }

    /// <summary>
    /// PF (EPF) wages: the basic and the earnings that count towards PF; null on payslips calculated before it was kept (then the basic).
    /// </summary>
    public decimal? PfWages { get; private set; }

    /// <summary>
    /// ESI wages: the earnings that count towards ESI; null on payslips calculated before it was kept (then gross less reimbursements).
    /// </summary>
    public decimal? EsiWages { get; private set; }

    /// <summary>
    /// Pay from components marked not taxable, left out of taxable income; null on payslips calculated before it was kept.
    /// </summary>
    public decimal? NonTaxablePay { get; private set; }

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
        IEnumerable<PayslipItem> items,
        decimal? paidDays = null,
        decimal? lopDays = null,
        decimal? pfWages = null,
        decimal? esiWages = null,
        decimal? nonTaxablePay = null)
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
            PaidDays = paidDays,
            LopDays = lopDays,
            PfWages = pfWages,
            EsiWages = esiWages,
            NonTaxablePay = nonTaxablePay,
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
