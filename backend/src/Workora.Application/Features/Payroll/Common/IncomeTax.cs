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

    /// <summary>The leave travel allowance component code.</summary>
    public const string LtaCode = "LTA";

    /// <summary>The part of the basic that counts for the HRA exemption outside the cities named by law.</summary>
    public const decimal HraRateElsewhere = 0.40m;

    /// <summary>The part of the basic that counts for the HRA exemption in the cities named by law.</summary>
    public const decimal HraRateInCity = 0.50m;

    /// <summary>The least rate of tax on salary without a PAN.</summary>
    public const decimal NoPanRate = 0.20m;

    /// <summary>The payslip line when the 20% rate set the tax, so HR and the employee see why.</summary>
    public const string NoPanName = "Income tax (TDS) at 20%, no PAN";

    /// <summary>The first tax year these rates are for.</summary>
    public const int FirstYear = 2025;

    /// <summary>The first tax year in which Bengaluru, Hyderabad, Pune and Ahmedabad count as such cities.</summary>
    public const int MoreHraCitiesFrom = 2026;

    // Where the surcharge starts or rises; just above each, tax with surcharge grows by no more than the income (marginal relief).
    private static readonly decimal[] SurchargeSteps = { 50_000_000m, 20_000_000m, 10_000_000m, 5_000_000m };

    /// <summary>
    /// A year's (or a month's) pay: wages (gross less reimbursements), basic, HRA, professional tax, and the part of the wages from
    /// components marked not taxable.
    /// </summary>
    public sealed record Pay(decimal Wages, decimal Basic, decimal Hra, decimal ProfessionalTax, decimal NonTaxable = 0m)
    {
        /// <summary>Nothing paid.</summary>
        public static readonly Pay None = new(0m, 0m, 0m, 0m);

        /// <summary>Adds two amounts of pay.</summary>
        public Pay Plus(Pay other) => new(Wages + other.Wages, Basic + other.Basic, Hra + other.Hra, ProfessionalTax + other.ProfessionalTax,
            NonTaxable + other.NonTaxable);

        /// <summary>This pay times a number of months.</summary>
        public Pay Times(int months) => new(Wages * months, Basic * months, Hra * months, ProfessionalTax * months, NonTaxable * months);
    }

    /// <summary>
    /// What the employee declared for the year. The deductions, the rent and the HRA rate of the city they rent in are used under the
    /// old regime; pay and tax from an earlier employer of the year under both.
    /// </summary>
    public sealed record Declared(decimal Section80C, decimal Section80D, decimal RentPaid, decimal HomeLoanInterest, decimal Other,
        decimal HraRate = HraRateElsewhere, decimal EarlierIncome = 0m, decimal EarlierTax = 0m);

    /// <summary>
    /// True when a component's pay is left out of taxable income: an earning marked not taxable. HRA and LTA are never left out by the
    /// mark, as their exemption depends on the rent paid and on proof of travel.
    /// </summary>
    public static bool IsLeftOut(PayrollCalculator.ComponentInput component) =>
        component is { Type: ComponentType.Earning, IsTaxable: false }
        && !string.Equals(component.Code, HraCode, StringComparison.OrdinalIgnoreCase)
        && !string.Equals(component.Code, LtaCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>The part of the basic that counts for the HRA exemption when renting in <paramref name="city"/> in a tax year.</summary>
    public static decimal HraRate(RentCity? city, int financialYear) => city switch
    {
        RentCity.Delhi or RentCity.Mumbai or RentCity.Kolkata or RentCity.Chennai => HraRateInCity,
        RentCity.Bengaluru or RentCity.Hyderabad or RentCity.Pune or RentCity.Ahmedabad when financialYear >= MoreHraCitiesFrom => HraRateInCity,
        _ => HraRateElsewhere
    };

    /// <summary>The months left in the financial year, this one included (April 12 ... March 1).</summary>
    public static int MonthsLeft(int month) => month >= 4 ? 16 - month : 4 - month;

    /// <summary>The HRA exemption: the least of HRA received, rent less 10% of basic, and 40% (or the city's 50%) of basic.</summary>
    public static decimal HraExemption(decimal hra, decimal basic, decimal rentPaid, decimal rate = HraRateElsewhere) =>
        Math.Max(0m, Math.Min(hra, Math.Min(rentPaid - 0.10m * basic, rate * basic)));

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
        decimal Total,
        decimal NonTaxable = 0m,
        decimal EarlierIncome = 0m)
    {
        /// <summary>Income under the head "Salaries": taxable wages and an earlier employer's pay less the HRA exemption, standard deduction and professional tax.</summary>
        public decimal Salaries => Math.Max(0m, Wages - NonTaxable + EarlierIncome - HraExemption - StandardDeduction - ProfessionalTax);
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
            declaration.AllowedFor(TaxProofSection.Other), HraRate(declaration.RentCity, declaration.FinancialYearStart),
            declaration.PreviousEmployerIncome, declaration.PreviousEmployerTax));
    }

    /// <summary>The year's tax worked out from its pay and declaration.</summary>
    public static Computation Compute(TaxRegime regime, Pay year, Declared? declared)
    {
        var earlier = Math.Max(0m, declared?.EarlierIncome ?? 0m);
        var salary = Math.Max(0m, year.Wages - year.NonTaxable) + earlier;
        decimal hra = 0m, standard, pt = 0m, home = 0m, c80 = 0m, d80 = 0m, other = 0m;
        if (regime != TaxRegime.Old)
        {
            standard = Math.Min(NewStandardDeduction, salary);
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
            hra = HraExemption(year.Hra, year.Basic, d.RentPaid, d.HraRate);
        }

        var taxable = Math.Max(0m, salary - (standard + pt + c80 + d80 + home + other + hra));
        var (slab, rebate, surcharge, cess, total) = TaxParts(regime, taxable);
        return new Computation(regime, year.Wages, hra, standard, pt, home, c80, d80, other, taxable, slab, rebate, surcharge, cess, total, year.NonTaxable, earlier);
    }

    /// <summary>The year's taxable income under the regime.</summary>
    public static decimal Taxable(TaxRegime regime, Pay year, Declared? declared) => Compute(regime, year, declared).Taxable;

    /// <summary>The year's tax on a taxable income, with rebate, surcharge and cess, in whole rupees.</summary>
    public static decimal AnnualTax(TaxRegime regime, decimal taxable) => TaxParts(regime, taxable).Total;

    /// <summary>The tax on a taxable income in its parts: by the slabs, the section 87A rebate, surcharge, cess and the rounded total.</summary>
    public static (decimal SlabTax, decimal Rebate, decimal Surcharge, decimal Cess, decimal Total) TaxParts(TaxRegime regime, decimal taxable)
    {
        var slabs = regime == TaxRegime.Old ? OldSlabs : NewSlabs;
        var slab = SlabTax(slabs, taxable);
        var tax = slab;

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
        var step = SurchargeSteps.FirstOrDefault(s => taxable > s);
        if (step > 0m)
        {
            var atStep = SlabTax(slabs, step) * (1m + SurchargeRate(regime, step));
            surcharge = Math.Min(surcharge, Math.Max(0m, atStep + (taxable - step) - tax));
        }

        var cess = (tax + surcharge) * CessRate;
        return (slab, slab - tax, surcharge, cess, Math.Round(tax + surcharge + cess, 0, MidpointRounding.AwayFromZero));
    }

    private static decimal SlabTax((decimal UpTo, decimal Rate)[] slabs, decimal taxable)
    {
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

        return tax;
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
        var deducted = deductedSoFar + Math.Max(0m, declared?.EarlierTax ?? 0m);
        return Math.Max(0m, Math.Round((tax - deducted) / left, 0, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// This month's TDS for someone who has not given a PAN: 20% of the month's share of the year's taxable income, without cess,
    /// when that is more than the normal tax (section 206AA of the 1961 Act, section 397(2) of the 2025 Act). Earlier months are
    /// not caught up. Nobody pays it whose taxable income is within the tax-free slab.
    /// </summary>
    /// <returns>The tax, and whether the 20% rate set it.</returns>
    public static (decimal Tax, bool AtNoPanRate) MonthlyWithoutPan(TaxRegime regime, Pay paidSoFar, Pay thisMonth, int month, decimal deductedSoFar, Declared? declared)
    {
        var normal = Monthly(regime, paidSoFar, thisMonth, month, deductedSoFar, declared);
        var year = Compute(regime, paidSoFar.Plus(thisMonth.Times(MonthsLeft(month))), declared);
        var yearTax = NoPanRate * year.Taxable;
        if (year.Taxable <= TaxFreeSlab(regime) || year.Total >= yearTax) return (normal, false);

        var salary = year.Wages - year.NonTaxable + year.EarlierIncome;
        var share = yearTax * Math.Max(0m, thisMonth.Wages - thisMonth.NonTaxable) / salary;
        // Never more than 20% over the whole year, whatever was deducted before.
        var left = yearTax - deductedSoFar - Math.Max(0m, declared?.EarlierTax ?? 0m);
        var tax = Math.Max(0m, Math.Round(Math.Min(share, left), 0, MidpointRounding.AwayFromZero));
        return tax > normal ? (tax, true) : (normal, false);
    }

    /// <summary>The taxable income below which there is no tax: the first slab of the regime.</summary>
    public static decimal TaxFreeSlab(TaxRegime regime) => (regime == TaxRegime.Old ? OldSlabs : NewSlabs)[0].UpTo;
}
