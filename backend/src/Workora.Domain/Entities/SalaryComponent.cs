using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// Line item breakdown component for a salary structure.
/// </summary>
public class SalaryComponent : TenantEntity
{
    /// <summary>
    /// Foreign key identifier for the parent salary structure.
    /// </summary>
    public int SalaryStructureId { get; private set; }

    /// <summary>
    /// Navigation property to the salary structure.
    /// </summary>
    public SalaryStructure SalaryStructure { get; private set; } = null!;

    /// <summary>
    /// Display name of the component (e.g. Basic Salary, HRA, Medical, Provident Fund).
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Code identifier (e.g. BASIC, HRA, PF, TAX).
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Earning or Deduction.
    /// </summary>
    public ComponentType Type { get; private set; }

    /// <summary>
    /// Fixed or Percentage.
    /// </summary>
    public CalculationType CalculationType { get; private set; }

    /// <summary>
    /// Default rate or percentage amount.
    /// </summary>
    public decimal DefaultValue { get; private set; }

    /// <summary>
    /// Indicates whether this component is subject to income tax calculation.
    /// </summary>
    public bool IsTaxable { get; private set; }

    /// <summary>The formula, when the line is worked out by one.</summary>
    public string? Formula { get; private set; }

    /// <summary>Whether the earning counts towards PF (EPF) wages; always false for deductions.</summary>
    public bool IsPfWage { get; private set; }

    /// <summary>Whether the earning counts towards ESI wages; always false for deductions.</summary>
    public bool IsEsiWage { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private SalaryComponent() { }

    /// <summary>
    /// Creates a new SalaryComponent item.
    /// </summary>
    public static SalaryComponent Create(
        int salaryStructureId,
        string name,
        string code,
        ComponentType type,
        CalculationType calculationType,
        decimal defaultValue,
        bool isTaxable = true,
        string? formula = null,
        bool isPfWage = false,
        bool isEsiWage = true)
    {
        return new SalaryComponent
        {
            IsPfWage = type == ComponentType.Earning && isPfWage,
            IsEsiWage = type == ComponentType.Earning && isEsiWage,
            SalaryStructureId = salaryStructureId,
            Name = name,
            Code = code.ToUpperInvariant(),
            Type = type,
            CalculationType = calculationType,
            DefaultValue = defaultValue,
            IsTaxable = isTaxable,
            Formula = calculationType == CalculationType.Formula ? formula?.Trim() : null,
            IsActive = true
        };
    }

    /// <summary>
    /// Updates the salary component parameters.
    /// </summary>
    public void Update(
        string name,
        string code,
        ComponentType type,
        CalculationType calculationType,
        decimal defaultValue,
        bool isTaxable,
        string? formula = null,
        bool isPfWage = false,
        bool isEsiWage = true)
    {
        IsPfWage = type == ComponentType.Earning && isPfWage;
        IsEsiWage = type == ComponentType.Earning && isEsiWage;
        Name = name;
        Code = code.ToUpperInvariant();
        Type = type;
        CalculationType = calculationType;
        DefaultValue = defaultValue;
        IsTaxable = isTaxable;
        Formula = calculationType == CalculationType.Formula ? formula?.Trim() : null;
    }
}
