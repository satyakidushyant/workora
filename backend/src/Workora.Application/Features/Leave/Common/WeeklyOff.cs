using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// A company's weekly days off, read from the "WeeklyOffPolicy" setting
/// (for example "Sunday", "Saturday,Sunday" or "Sunday,AlternateSaturday").
/// </summary>
public sealed class WeeklyOff
{
    private readonly HashSet<DayOfWeek> _days;
    private readonly bool _alternateSaturday;

    private WeeklyOff(HashSet<DayOfWeek> days, bool alternateSaturday)
    {
        _days = days;
        _alternateSaturday = alternateSaturday;
    }

    /// <summary>The days off every week, Sunday first.</summary>
    public IReadOnlyList<DayOfWeek> Days => _days.OrderBy(d => d).ToList();

    /// <summary>Whether the 2nd and 4th Saturday of each month are off too.</summary>
    public bool AlternateSaturdays => _alternateSaturday;

    /// <summary>
    /// The setting value for these days, for example "Saturday,Sunday" or "Sunday,AlternateSaturday".
    /// </summary>
    public static string Format(IEnumerable<DayOfWeek> days, bool alternateSaturdays)
    {
        var parts = days.Distinct().OrderBy(d => ((int)d + 6) % 7).Select(d => d.ToString()).ToList();
        if (alternateSaturdays) parts.Add(HolidayLimits.AlternateSaturdayToken);
        return string.Join(",", parts);
    }

    /// <summary>
    /// Sunday only, the default when nothing is set.
    /// </summary>
    public static WeeklyOff Default => Parse(null);

    /// <summary>
    /// Reads the setting value. Unknown words are ignored; an empty value means Sunday.
    /// </summary>
    public static WeeklyOff Parse(string? value)
    {
        var days = new HashSet<DayOfWeek>();
        var alternateSaturday = false;
        foreach (var part in (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.Equals(HolidayLimits.AlternateSaturdayToken, StringComparison.OrdinalIgnoreCase))
            {
                alternateSaturday = true;
            }
            else if (Enum.TryParse<DayOfWeek>(part, true, out var day))
            {
                days.Add(day);
            }
        }

        if (days.Count == 0)
        {
            days.Add(DayOfWeek.Sunday);
        }

        return new WeeklyOff(days, alternateSaturday && !days.Contains(DayOfWeek.Saturday));
    }

    /// <summary>
    /// True on a weekly day off. "Alternate Saturday" means the 2nd and 4th Saturday of the month.
    /// </summary>
    public bool IsOff(DateOnly date)
    {
        if (_days.Contains(date.DayOfWeek))
        {
            return true;
        }

        if (_alternateSaturday && date.DayOfWeek == DayOfWeek.Saturday)
        {
            var week = (date.Day - 1) / 7 + 1;
            return week == 2 || week == 4;
        }

        return false;
    }
}
