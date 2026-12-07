using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// One of a company's earning or deduction heads (HRA, conveyance, PF...). Salary structures copy a payhead's line when it is picked,
/// so a change here does not change the structures already built.
/// </summary>
public class Payhead : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Gets the company the payhead belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the code in capitals, e.g. HRA; unique within the company. Payslip lines carry it.</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Gets the name, e.g. House rent allowance.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets whether it is added to or taken from pay.</summary>
    public ComponentType Type { get; private set; }

    /// <summary>Gets the kind of pay.</summary>
    public PayheadCategory Category { get; private set; }

    /// <summary>Gets how the amount is worked out.</summary>
    public CalculationType CalculationType { get; private set; }

    /// <summary>Gets the usual monthly amount, or the percentage.</summary>
    public decimal DefaultValue { get; private set; }

    /// <summary>Gets whether income tax applies.</summary>
    public bool IsTaxable { get; private set; }

    /// <summary>The formula, when the payhead is worked out by one.</summary>
    public string? Formula { get; private set; }

    /// <summary>Gets whether the earning counts towards PF (EPF) wages; always false for deductions.</summary>
    public bool IsPfWage { get; private set; }

    /// <summary>Gets whether the earning counts towards ESI wages; always false for deductions.</summary>
    public bool IsEsiWage { get; private set; }

    private Payhead() { }

    /// <summary>Whether an earning of this category usually counts towards ESI wages: every earning but a reimbursement.</summary>
    public static bool UsualEsiWage(ComponentType type, PayheadCategory category) =>
        type == ComponentType.Earning && category != PayheadCategory.Reimbursement;

    /// <summary>Creates a payhead in use.</summary>
    public static Payhead Create(int companyId, string code, string name, ComponentType type, PayheadCategory category,
        CalculationType calculationType, decimal defaultValue, bool isTaxable, string? formula = null, bool isPfWage = false, bool? isEsiWage = null) => new()
    {
        IsPfWage = type == ComponentType.Earning && isPfWage,
        IsEsiWage = type == ComponentType.Earning && (isEsiWage ?? UsualEsiWage(type, category)),
        CompanyId = companyId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Type = type,
        Category = category,
        CalculationType = calculationType,
        DefaultValue = defaultValue,
        IsTaxable = isTaxable,
        Formula = calculationType == CalculationType.Formula ? formula?.Trim() : null,
        IsActive = true,
    };

    /// <summary>Changes the payhead.</summary>
    public void Update(string code, string name, ComponentType type, PayheadCategory category, CalculationType calculationType,
        decimal defaultValue, bool isTaxable, string? formula = null, bool isPfWage = false, bool? isEsiWage = null)
    {
        IsPfWage = type == ComponentType.Earning && isPfWage;
        IsEsiWage = type == ComponentType.Earning && (isEsiWage ?? UsualEsiWage(type, category));
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Type = type;
        Category = category;
        CalculationType = calculationType;
        DefaultValue = defaultValue;
        IsTaxable = isTaxable;
        Formula = calculationType == CalculationType.Formula ? formula?.Trim() : null;
    }

    /// <summary>Offers the payhead for new structures, or stops offering it.</summary>
    public void SetActive(bool isActive) => IsActive = isActive;
}
