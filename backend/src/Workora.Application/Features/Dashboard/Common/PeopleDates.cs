using Workora.Application.Features.Dashboard.DTOs;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Dashboard.Common;

/// <summary>
/// Upcoming birthdays and work anniversaries (pure). Only the next date is worked out; the birth year and age never leave the server.
/// A 29 February date falls on 28 February in a year that is not a leap year.
/// </summary>
public static class PeopleDates
{
    /// <summary>The day and month of <paramref name="date"/> in <paramref name="year"/> (29 February becomes 28 February outside leap years).</summary>
    /// <param name="date">The date (its year is ignored).</param>
    /// <param name="year">The year.</param>
    /// <returns>The date in that year.</returns>
    public static DateOnly InYear(DateOnly date, int year) =>
        date is { Month: 2, Day: 29 } && !DateTime.IsLeapYear(year) ? new DateOnly(year, 2, 28) : new DateOnly(year, date.Month, date.Day);

    /// <summary>The next time the day and month of <paramref name="date"/> come round, today included.</summary>
    /// <param name="date">The date (its year is ignored).</param>
    /// <param name="today">Today.</param>
    /// <returns>The next occurrence.</returns>
    public static DateOnly NextOccurrence(DateOnly date, DateOnly today)
    {
        var thisYear = InYear(date, today.Year);
        return thisYear >= today ? thisYear : InYear(date, today.Year + 1);
    }

    /// <summary>The months (1-12) the days of a window starting today fall in, for a cheap first filter in the database.</summary>
    /// <param name="today">Today, the first day.</param>
    /// <param name="days">How many days.</param>
    /// <returns>The months.</returns>
    public static IReadOnlyList<int> MonthsOf(DateOnly today, int days)
    {
        var months = new List<int>();
        for (var day = today; day < today.AddDays(days); day = day.AddDays(1))
        {
            if (!months.Contains(day.Month)) months.Add(day.Month);
        }

        // A 29 February birthday shows on 28 February in other years, which is in February too.
        return months;
    }

    /// <summary>Birthdays from today within <paramref name="days"/> days, the nearest first (then by name), at most <paramref name="take"/>.</summary>
    /// <param name="people">The candidates.</param>
    /// <param name="today">Today.</param>
    /// <param name="days">The window, today being the first day.</param>
    /// <param name="take">Most to return.</param>
    /// <returns>The birthdays.</returns>
    public static List<BirthdayDto> Birthdays(IEnumerable<PeopleDatesRow> people, DateOnly today, int days, int take) =>
        people
            .Select(p => (Person: p, Date: NextOccurrence(p.DateOfBirth, today)))
            .Select(x => (x.Person, x.Date, DaysAway: x.Date.DayNumber - today.DayNumber))
            .Where(x => x.DaysAway < days)
            .OrderBy(x => x.DaysAway).ThenBy(x => x.Person.FirstName, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Person.LastName, StringComparer.OrdinalIgnoreCase)
            .Take(take)
            .Select(x => new BirthdayDto(x.Person.Uuid, NameOf(x.Person), x.Person.Designation, null, x.Date, x.DaysAway, x.DaysAway == 0))
            .ToList();

    /// <summary>
    /// Work anniversaries from today within <paramref name="days"/> days (one completed year or more on the day), the nearest first, at most
    /// <paramref name="take"/>.
    /// </summary>
    /// <param name="people">The candidates.</param>
    /// <param name="today">Today.</param>
    /// <param name="days">The window, today being the first day.</param>
    /// <param name="take">Most to return.</param>
    /// <returns>The anniversaries.</returns>
    public static List<AnniversaryDto> Anniversaries(IEnumerable<PeopleDatesRow> people, DateOnly today, int days, int take) =>
        people
            .Select(p => (Person: p, Date: NextOccurrence(p.HireDate, today)))
            .Select(x => (x.Person, x.Date, Years: x.Date.Year - x.Person.HireDate.Year, DaysAway: x.Date.DayNumber - today.DayNumber))
            .Where(x => x.DaysAway < days && x.Years >= 1)
            .OrderBy(x => x.DaysAway).ThenBy(x => x.Person.FirstName, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Person.LastName, StringComparer.OrdinalIgnoreCase)
            .Take(take)
            .Select(x => new AnniversaryDto(x.Person.Uuid, NameOf(x.Person), x.Person.Designation, null, x.Date, x.Years, x.DaysAway, x.DaysAway == 0))
            .ToList();

    private static string NameOf(PeopleDatesRow p) => $"{p.FirstName} {p.LastName}".Trim();
}
