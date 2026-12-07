using System.Globalization;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// A company's leave year: January to December, or its financial year (for example April to March) when the company chose that.
/// A leave year is known by the calendar year it starts in (2026 is April 2026 to March 2027); balances are kept per leave year.
/// </summary>
/// <param name="StartMonth">The month the leave year starts in (1 for the calendar year).</param>
/// <param name="FollowsFinancialYear">Whether the company's leave year follows its financial year.</param>
public sealed record LeaveYear(int StartMonth, bool FollowsFinancialYear)
{
    /// <summary>January to December.</summary>
    public static readonly LeaveYear Calendar = new(1, false);

    /// <summary>The leave year a day falls in.</summary>
    public int KeyOf(DateOnly date) => date.Month >= StartMonth ? date.Year : date.Year - 1;

    /// <summary>The first day of a leave year.</summary>
    public DateOnly Start(int key) => new(key, StartMonth, 1);

    /// <summary>The last day of a leave year.</summary>
    public DateOnly End(int key) => Start(key).AddYears(1).AddDays(-1);

    /// <summary>"2026", or "2026-27" for a year that does not start in January.</summary>
    public string Name(int key) => StartMonth == 1
        ? key.ToString(CultureInfo.InvariantCulture)
        : string.Create(CultureInfo.InvariantCulture, $"{key}-{(key + 1) % 100:D2}");

    /// <summary>Months of the leave year credited by <paramref name="today"/>: 0 before it starts, 12 once it has ended.</summary>
    public int MonthsCredited(int key, DateOnly today) =>
        Math.Clamp(today.Year * 12 + today.Month - (key * 12 + StartMonth) + 1, 0, 12);
}

/// <summary>Finds a company's leave year.</summary>
public interface ILeaveYears
{
    /// <summary>The company's leave year: its financial year when the company chose that, otherwise the calendar year.</summary>
    Task<LeaveYear> ForCompanyAsync(int companyId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads the company's leave year from its setting and, when it follows the financial year, the start month of its current
/// financial year (else its latest; April when it has none).
/// </summary>
public sealed class LeaveYears : ILeaveYears
{
    /// <summary>The financial year's start month when the company has no financial year yet.</summary>
    public const int UsualStartMonth = 4;

    private readonly ICompanySettings _settings;
    private readonly IFinancialYearRepository _years;
    private readonly Dictionary<int, LeaveYear> _known = new();

    /// <summary>Initializes a new instance of the <see cref="LeaveYears"/> class.</summary>
    public LeaveYears(ICompanySettings settings, IFinancialYearRepository years)
    {
        _settings = settings;
        _years = years;
    }

    /// <inheritdoc />
    public async Task<LeaveYear> ForCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (_known.TryGetValue(companyId, out var known)) return known;
        var year = LeaveYear.Calendar;
        if (await _settings.GetAsync(companyId, CompanySettingCatalog.LeaveFollowsFinancialYear, cancellationToken) == 1m)
        {
            var all = await _years.GetForCompanyAsync(companyId, cancellationToken);
            var fy = all.FirstOrDefault(y => y.IsCurrent) ?? all.OrderByDescending(y => y.StartDate).FirstOrDefault();
            year = new LeaveYear(fy?.StartDate.Month ?? UsualStartMonth, true);
        }

        _known[companyId] = year;
        return year;
    }
}
