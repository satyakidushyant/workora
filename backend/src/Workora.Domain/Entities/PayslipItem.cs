using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Breakdown line item on a payslip.
/// </summary>
public class PayslipItem : TenantEntity
{
    /// <summary>
    /// Foreign key identifier for the parent payslip.
    /// </summary>
    public int PayslipId { get; private set; }

    /// <summary>
    /// Navigation property to the payslip.
    /// </summary>
    public Payslip Payslip { get; private set; } = null!;

    /// <summary>
    /// Name of the compensation component (e.g. Basic Salary, HRA, Provident Fund).
    /// </summary>
    public string ComponentName { get; private set; } = null!;

    /// <summary>
    /// Code of the compensation component.
    /// </summary>
    public string ComponentCode { get; private set; } = null!;

    /// <summary>
    /// Earning or Deduction.
    /// </summary>
    public ComponentType Type { get; private set; }

    /// <summary>
    /// Evaluated line item amount.
    /// </summary>
    public decimal Amount { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private PayslipItem() { }

    /// <summary>
    /// Creates a new PayslipItem instance.
    /// </summary>
    public static PayslipItem Create(
        int payslipId,
        string componentName,
        string componentCode,
        ComponentType type,
        decimal amount)
    {
        return new PayslipItem
        {
            PayslipId = payslipId,
            ComponentName = componentName,
            ComponentCode = componentCode,
            Type = type,
            Amount = amount,
            IsActive = true
        };
    }
}
