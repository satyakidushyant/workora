using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Professional tax by state (FR-29.3): the monthly amount a payslip deducts, from the state of the
/// employee's branch, the month's wages (gross less reimbursements), the month and, in Maharashtra, gender.
/// States without professional tax, or not covered here, deduct nothing.
/// </summary>
public static class ProfessionalTax
{
    /// <summary>The payslip line code (the same code a salary structure's own PT component uses).</summary>
    public const string Code = StatutoryCodes.Pt;

    /// <summary>The payslip line name.</summary>
    public const string Name = "Professional tax";

    /// <summary>Indian states and union territories by two-letter code.</summary>
    public static readonly IReadOnlyDictionary<string, string> States = new Dictionary<string, string>
    {
        ["AN"] = "Andaman and Nicobar Islands", ["AP"] = "Andhra Pradesh", ["AR"] = "Arunachal Pradesh", ["AS"] = "Assam",
        ["BR"] = "Bihar", ["CH"] = "Chandigarh", ["CG"] = "Chhattisgarh", ["DH"] = "Dadra and Nagar Haveli and Daman and Diu",
        ["DL"] = "Delhi", ["GA"] = "Goa", ["GJ"] = "Gujarat", ["HR"] = "Haryana", ["HP"] = "Himachal Pradesh",
        ["JK"] = "Jammu and Kashmir", ["JH"] = "Jharkhand", ["KA"] = "Karnataka", ["KL"] = "Kerala", ["LA"] = "Ladakh",
        ["LD"] = "Lakshadweep", ["MP"] = "Madhya Pradesh", ["MH"] = "Maharashtra", ["MN"] = "Manipur", ["ML"] = "Meghalaya",
        ["MZ"] = "Mizoram", ["NL"] = "Nagaland", ["OD"] = "Odisha", ["PY"] = "Puducherry", ["PB"] = "Punjab",
        ["RJ"] = "Rajasthan", ["SK"] = "Sikkim", ["TN"] = "Tamil Nadu", ["TS"] = "Telangana", ["TR"] = "Tripura",
        ["UP"] = "Uttar Pradesh", ["UK"] = "Uttarakhand", ["WB"] = "West Bengal",
    };

    /// <summary>The states whose slabs payroll applies.</summary>
    public static readonly IReadOnlySet<string> StatesWithSlabs = new HashSet<string> { "AP", "GJ", "KA", "MH", "TN", "TS", "WB" };

    /// <summary>True for an empty state or a known two-letter code.</summary>
    public static bool IsKnownState(string? state) =>
        string.IsNullOrWhiteSpace(state) || States.ContainsKey(state.Trim().ToUpperInvariant());

    /// <summary>True for a known Indian state code: payroll then also projects income tax (TDS).</summary>
    public static bool InIndia(string? state) =>
        !string.IsNullOrWhiteSpace(state) && States.ContainsKey(state.Trim().ToUpperInvariant());

    /// <summary>True when payroll deducts professional tax for the state.</summary>
    public static bool HasSlabs(string? state) =>
        !string.IsNullOrWhiteSpace(state) && StatesWithSlabs.Contains(state.Trim().ToUpperInvariant());

    /// <summary>
    /// The month's professional tax.
    /// </summary>
    /// <param name="state">The branch's state code.</param>
    /// <param name="gender">The employee's gender (Maharashtra exempts women up to 25,000).</param>
    /// <param name="wages">The month's wages: gross pay less reimbursements.</param>
    /// <param name="month">The payroll month, 1 to 12 (February carries the year's balance in some states).</param>
    public static decimal Monthly(string? state, Gender gender, decimal wages, int month)
    {
        var february = month == 2;
        switch (state?.Trim().ToUpperInvariant())
        {
            case "MH":
                if (gender == Gender.Female)
                {
                    return wages <= 25_000m ? 0m : february ? 300m : 200m;
                }

                return wages <= 7_500m ? 0m : wages <= 10_000m ? 175m : february ? 300m : 200m;
            case "KA":
                return wages < 25_000m ? 0m : february ? 300m : 200m;
            case "GJ":
                return wages < 12_000m ? 0m : 200m;
            case "WB":
                return wages <= 10_000m ? 0m : wages <= 15_000m ? 110m : wages <= 25_000m ? 130m : wages <= 40_000m ? 150m : 200m;
            case "AP":
            case "TS":
                return wages <= 15_000m ? 0m : wages <= 20_000m ? 150m : 200m;
            case "TN":
                // Tamil Nadu taxes half-yearly income; payroll spreads the half-year amount over six months.
                var halfYear = wages * 6m;
                var tax = halfYear <= 21_000m ? 0m : halfYear <= 30_000m ? 180m : halfYear <= 45_000m ? 425m
                    : halfYear <= 60_000m ? 930m : halfYear <= 75_000m ? 1_025m : 1_250m;
                return Math.Round(tax / 6m, 2, MidpointRounding.AwayFromZero);
            default:
                return 0m;
        }
    }
}
