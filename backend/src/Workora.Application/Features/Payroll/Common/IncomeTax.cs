using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Monthly income tax (TDS) by projection (FR-29.4), FY 2025-26 rates: the year's taxable income is projected
/// from wages already paid in the financial year plus this month's wages for each month left, less the regime's
/// deductions; the year's tax (slabs, the section 87A rebate with marginal relief, surcharge and 4% cess) less
/// the TDS already deducted is spread over the months left, this one included.
/// </summary>
public static class IncomeTax
{
    /// <summary>The payslip line code (the same code a salary structure's own TDS component uses).</summary>
    public const string Code = StatutoryCodes.Tds;

    /// <summary>The payslip line name.</summary>
    public const string Name = "Income tax (TDS)";

    /// <summary>The basic pay component code.</summary>
    public const string BasicCode = "BASIC";

    /// <summary>The house rent allowance component code.</summary>
    public const string HraCode = "HRA";

    /// <summary>Standard deduction under the new regime.</summary>
    public const decimal NewStandardDeduction = 75_000m;

    /// <summary>Standard deduction under the old regime.</summary>
    public const decimal OldStandardDeduction = 50_000m;

    /// <summary>Section 80C limit.</summary>
    public const decimal Section80CLimit = 150_000m;

    /// <summary>Section 80D limit (self, family and senior-citizen parents).</summary>
    public const decimal Section80DLimit = 100_000m;

    /// <summary>Section 24(b) limit on interest for a self-occupied home.</summary>
    public const decimal HomeLoanInterestLimit = 200_000m;

    /// <summary>Health and education cess on tax plus surcharge.</summary>
    public const decimal CessRate = 0.04m;

    private static readonly (decimal UpTo, decimal Rate)[] NewSlabs =
    {
        (400_000m, 0m), (800_000m, 0.05m), (1_200_000m, 0.10m), (1_600_000m, 0.15m), (2_000_000m, 0.20m), (2_400_000m, 0.25m), (decimal.MaxValue, 0.30m),
    };

    private static readonly (decimal UpTo, decimal Rate)[] OldSlabs =
    {
        (250_000m, 0m), (500_000m, 0.05m), (1_000_000m, 0.20m), (decimal.MaxValue, 0.30m),
    };

    /// <summary>A year's (or a month's) pay: wages (gross less reimbursements), basic, HRA and professional tax.</summary>
    public sealed record Pay(decimal Wages, decimal Basic, decimal Hra, decimal ProfessionalTax)
    {
        /// <summary>Nothing paid.</summary>
        public static readonly Pay None = new(0m, 0m, 0m, 0m);

        /// <summary>Adds two amounts of pay.</summary>
        public Pay Plus(Pay other) => new(Wages + other.Wages, Basic + other.Basic, Hra + other.Hra, ProfessionalTax + other.ProfessionalTax);

        /// <summary>This pay times a number of months.</summary>
        public Pay Times(int months) => new(Wages * months, Basic * months, Hra * months, ProfessionalTax * months);
    }

    /// <summary>What the employee declared for the year (used under the old regime).</summary>
    public sealed record Declared(decimal Section80C, decimal Section80D, decimal RentPaid, decimal HomeLoanInterest, decimal Other);

    /// <summary>The months left in the financial year, this one included (April 12 ... March 1).</summary>
    public static int MonthsLeft(int month) => month >= 4 ? 16 - month : 4 - month;

    /// <summary>The HRA exemption: the least of HRA received, rent less 10% of basic, and 40% of basic.</summary>
    public static decimal HraExemption(decimal hra, decimal basic, decimal rentPaid) =>
        Math.Max(0m, Math.Min(hra, Math.Min(rentPaid - 0.10m * basic, 0.40m * basic)));

    /// <summary>A year's income tax worked out line by line, as Form 16 Part B shows it.</summary>
    public sealed record Computation(
        TaxRegime Regime,
        decimal Wages,
        decimal HraExemption,
        decimal StandardDeduction,
        decimal ProfessionalTax,
        decimal HomeLoanInterest,
        decimal Section80C,
        decimal Section80D,
        decimal Other,
        decimal Taxable,
        decimal SlabTax,
        decimal Rebate,
        decimal Surcharge,
        decimal Cess,
        decimal Total)
    {
        /// <summary>Income under the head "Salaries": wages less the HRA exemption, standard deduction and professional tax.</summary>
        public decimal Salaries => Math.Max(0m, Wages - HraExemption - StandardDeduction - ProfessionalTax);
    }

    /// <summary>The regime and declared amounts that count for a year: the declaration's unless it was rejected (then the new regime).</summary>
    public static (TaxRegime Regime, Declared? Declared) For(TaxDeclaration? declaration)
    {
        if (declaration == null || declaration.Status == TaxDeclarationStatus.Rejected)
        {
            return (TaxRegime.New, null);
        }

        // Once Finance closes proof checking, only what the verified proofs show counts (FR-29.5).
        return (declaration.Regime, new Declared(declaration.AllowedFor(TaxProofSection.Section80C), declaration.AllowedFor(TaxProofSection.Section80D),
            declaration.AllowedFor(TaxProofSection.Rent), declaration.AllowedFor(TaxProofSection.HomeLoanInterest),
            declaration.AllowedFor(TaxProofSection.Other)));
    }

    /// <summary>The year's tax worked out from its pay and declaration.</summary>
    public static Computation Compute(TaxRegime regime, Pay year, Declared? declared)
    {
        decimal hra = 0m, standard, pt = 0m, home = 0m, c80 = 0m, d80 = 0m, other = 0m;
        if (regime != TaxRegime.Old)
        {
            standard = Math.Min(NewStandardDeduction, Math.Max(0m, year.Wages));
        }
        else
        {
            var d = declared ?? new Declared(0m, 0m, 0m, 0m, 0m);
            standard = OldStandardDeduction;
            pt = year.ProfessionalTax;
            c80 = Math.Min(Math.Max(d.Section80C, 0m), Section80CLimit);
            d80 = Math.Min(Math.Max(d.Section80D, 0m), Section80DLimit);
            home = Math.Min(Math.Max(d.HomeLoanInterest, 0m), HomeLoanInterestLimit);
            other = Math.Max(d.Other, 0m);
            hra = HraExemption(year.Hra, year.Basic, d.RentPaid);
        }

        var taxable = Math.Max(0m, year.Wages - (standard + pt + c80 + d80 + home + other + hra));
        var (slab, rebate, surcharge, cess, total) = TaxParts(regime, taxable);
        return new Computation(regime, year.Wages, hra, standard, pt, home, c80, d80, other, taxable, slab, rebate, surcharge, cess, total);
    }

    /// <summary>The year's taxable income under the regime.</summary>
    public static decimal Taxable(TaxRegime regime, Pay year, Declared? declared) => Compute(regime, year, declared).Taxable;

    /// <summary>The year's tax on a taxable income, with rebate, surcharge and cess, in whole rupees.</summary>
    public static decimal AnnualTax(TaxRegime regime, decimal taxable) => TaxParts(regime, taxable).Total;

    /// <summary>The tax on a taxable income in its parts: by the slabs, the section 87A rebate, surcharge, cess and the rounded total.</summary>
    public static (decimal SlabTax, decimal Rebate, decimal Surcharge, decimal Cess, decimal Total) TaxParts(TaxRegime regime, decimal taxable)
    {
        var slabs = regime == TaxRegime.Old ? OldSlabs : NewSlabs;
        var tax = 0m;
        var lower = 0m;
        foreach (var (upTo, rate) in slabs)
        {
            if (taxable <= lower)
            {
                break;
            }

            tax += (Math.Min(taxable, upTo) - lower) * rate;
            lower = upTo;
        }

        var slab = tax;

        // Section 87A: no tax up to 12 lakh (new) or 5 lakh (old); just above 12 lakh the tax never exceeds the excess.
        if (regime == TaxRegime.Old)
        {
            if (taxable <= 500_000m)
            {
                tax = 0m;
            }
        }
        else
        {
            tax = taxable <= 1_200_000m ? 0m : Math.Min(tax, taxable - 1_200_000m);
        }

        var surcharge = tax * SurchargeRate(regime, taxable);
        var cess = (tax + surcharge) * CessRate;
        return (slab, slab - tax, surcharge, cess, Math.Round(tax + surcharge + cess, 0, MidpointRounding.AwayFromZero));
    }

    /// <summary>The surcharge rate by taxable income (capped at 25% under the new regime).</summary>
    public static decimal SurchargeRate(TaxRegime regime, decimal taxable) => taxable switch
    {
        > 50_000_000m => regime == TaxRegime.Old ? 0.37m : 0.25m,
        > 20_000_000m => 0.25m,
        > 10_000_000m => 0.15m,
        > 5_000_000m => 0.10m,
        _ => 0m,
    };

    /// <summary>
    /// This month's TDS: the projected year's tax less what was already deducted, over the months left.
    /// </summary>
    /// <param name="regime">The employee's regime (new unless an old-regime declaration stands).</param>
    /// <param name="paidSoFar">Pay in the financial year's earlier approved payrolls.</param>
    /// <param name="thisMonth">This month's pay.</param>
    /// <param name="month">The payroll month, 1 to 12.</param>
    /// <param name="deductedSoFar">TDS already deducted in the financial year.</param>
    /// <param name="declared">The year's declaration, if any.</param>
    public static decimal Monthly(TaxRegime regime, Pay paidSoFar, Pay thisMonth, int month, decimal deductedSoFar, Declared? declared)
    {
        var left = MonthsLeft(month);
        var year = paidSoFar.Plus(thisMonth.Times(left));
        var tax = AnnualTax(regime, Taxable(regime, year, declared));
        return Math.Max(0m, Math.Round((tax - deductedSoFar) / left, 0, MidpointRounding.AwayFromZero));
    }
}
