namespace Workora.Domain.Enums;

/// <summary>
/// The income-tax regime an employee chooses for a financial year.
/// </summary>
public enum TaxRegime
{
    /// <summary>Old regime: deductions such as 80C, 80D, HRA and home-loan interest apply.</summary>
    Old = 1,

    /// <summary>New regime: lower rates, most deductions do not apply.</summary>
    New = 2
}
