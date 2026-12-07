namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Statutory bonus under the Payment of Bonus Act (FR-29.7), from the financial year's approved payslips: a month
/// counts when the basic paid is at most 21,000; its bonus wages are that basic up to 7,000; the bonus is the chosen
/// rate (8.33% to 20%) of the year's bonus wages.
/// </summary>
public static class BonusRules
{
    /// <summary>The least bonus rate.</summary>
    public const decimal MinRate = 8.33m;

    /// <summary>The highest bonus rate.</summary>
    public const decimal MaxRate = 20m;

    /// <summary>The monthly basic above which a month does not count.</summary>
    public const decimal EligibilityCeiling = 21_000m;

    /// <summary>The monthly basic counted for bonus.</summary>
    public const decimal WageCeiling = 7_000m;

    /// <summary>A month's bonus wages, or null when the month does not count.</summary>
    public static decimal? MonthWages(decimal basic) =>
        basic <= 0m || basic > EligibilityCeiling ? null : Math.Min(basic, WageCeiling);

    /// <summary>The bonus on a year's bonus wages, in whole rupees.</summary>
    public static decimal Bonus(decimal bonusWages, decimal ratePercent) =>
        Math.Round(bonusWages * ratePercent / 100m, 0, MidpointRounding.AwayFromZero);
}
