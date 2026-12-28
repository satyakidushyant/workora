namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Indian income tax years run from April to March and are named by the year they start in.
/// </summary>
public static class TaxYear
{
    /// <summary>India's time zone.</summary>
    public static readonly TimeSpan India = TimeSpan.FromHours(5.5);

    /// <summary>The tax year a date falls in.</summary>
    public static int For(DateOnly date) => date.Month >= 4 ? date.Year : date.Year - 1;

    /// <summary>The (year, month) pairs of a tax year, April first.</summary>
    public static IReadOnlyList<(int Year, int Month)> Months(int financialYearStart) =>
        Enumerable.Range(0, 12)
            .Select(i => i < 9 ? (financialYearStart, i + 4) : (financialYearStart + 1, i - 8))
            .ToList();

    /// <summary>Period index (year * 12 + month) of April and March of a tax year.</summary>
    public static (int From, int To) PeriodRange(int financialYearStart) =>
        (financialYearStart * 12 + 4, (financialYearStart + 1) * 12 + 3);

    /// <summary>Current tax year in India.</summary>
    public static int Current(DateTimeOffset utcNow) =>
        For(DateOnly.FromDateTime(utcNow.ToOffset(India).DateTime));
}
