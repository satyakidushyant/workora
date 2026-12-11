using FluentAssertions;
using Workora.Application.Features.Dashboard.Common;
using Workora.Domain.Interfaces;

namespace Workora.Application.UnitTests.Features.Dashboard;

/// <summary>Next birthdays and work anniversaries on the employee dashboard (FR-AC.11).</summary>
public class PeopleDatesTests
{
    private static PeopleDatesRow Person(string first, DateOnly born, DateOnly? hired = null) =>
        new(Guid.NewGuid(), first, "Rao", "Engineer", born, hired ?? new DateOnly(2020, 1, 1));

    [Theory]
    [InlineData("1990-12-14", "2026-12-11", "2026-12-14")] // later this year
    [InlineData("1990-12-11", "2026-12-11", "2026-12-11")] // today
    [InlineData("1990-03-02", "2026-12-11", "2027-03-02")] // already passed: next year
    [InlineData("1992-02-29", "2026-02-01", "2026-02-28")] // 29 February in a year that is not a leap year
    [InlineData("1992-02-29", "2028-02-01", "2028-02-29")] // 29 February in a leap year
    [InlineData("1992-02-29", "2026-03-01", "2027-02-28")] // passed this year, next year is not a leap year
    [InlineData("1992-02-29", "2027-03-01", "2028-02-29")] // passed this year, next year is a leap year
    public void The_next_occurrence_is_today_or_later(string date, string today, string expected)
    {
        PeopleDates.NextOccurrence(DateOnly.Parse(date), DateOnly.Parse(today)).Should().Be(DateOnly.Parse(expected));
    }

    [Fact]
    public void Birthdays_wrap_from_december_into_january_and_never_carry_the_year_of_birth()
    {
        var today = new DateOnly(2026, 12, 20);
        var people = new[]
        {
            Person("Jan", new DateOnly(1988, 1, 5)),
            Person("Dec", new DateOnly(1995, 12, 20)),
            Person("Far", new DateOnly(1990, 2, 1)),
            Person("Past", new DateOnly(1990, 12, 19))
        };

        var birthdays = PeopleDates.Birthdays(people, today, 30, 10);

        birthdays.Select(b => (b.Name, b.Date, b.DaysAway, b.IsToday)).Should().Equal(
            ("Dec Rao", new DateOnly(2026, 12, 20), 0, true),
            ("Jan Rao", new DateOnly(2027, 1, 5), 16, false));
        birthdays.Should().OnlyContain(b => b.Date.Year >= today.Year && b.PhotoUrl == null);
    }

    [Fact]
    public void The_window_is_thirty_days_counting_today()
    {
        var today = new DateOnly(2026, 12, 11);
        var people = new[]
        {
            Person("Day29", new DateOnly(1990, 1, 9)), // 29 days away
            Person("Day30", new DateOnly(1990, 1, 10)) // 30 days away: outside
        };

        PeopleDates.Birthdays(people, today, 30, 10).Select(b => b.Name).Should().Equal("Day29 Rao");
    }

    [Fact]
    public void Birthdays_are_nearest_first_then_by_name_and_capped()
    {
        var today = new DateOnly(2026, 6, 1);
        var people = Enumerable.Range(0, 15).Select(i => Person($"P{i:00}", new DateOnly(1990, 6, 1 + i % 5))).ToList();

        var birthdays = PeopleDates.Birthdays(people, today, 30, 10);

        birthdays.Should().HaveCount(10);
        birthdays.Select(b => b.DaysAway).Should().BeInAscendingOrder();
        birthdays.Take(3).Select(b => b.Name).Should().Equal("P00 Rao", "P05 Rao", "P10 Rao");
    }

    [Fact]
    public void Anniversaries_count_completed_years_and_skip_the_joining_year()
    {
        var today = new DateOnly(2026, 12, 20);
        var people = new[]
        {
            Person("Five", new DateOnly(1990, 5, 5), new DateOnly(2021, 12, 25)),  // 5 years on 2026-12-25
            Person("Wrap", new DateOnly(1990, 5, 5), new DateOnly(2024, 1, 3)),    // 3 years on 2027-01-03
            Person("Today", new DateOnly(1990, 5, 5), new DateOnly(2016, 12, 20)), // 10 years today
            Person("New", new DateOnly(1990, 5, 5), new DateOnly(2026, 12, 20)),   // joined today: not an anniversary
            Person("Soon", new DateOnly(1990, 5, 5), new DateOnly(2026, 12, 28))   // joins later: not an anniversary
        };

        var anniversaries = PeopleDates.Anniversaries(people, today, 30, 10);

        anniversaries.Select(a => (a.Name, a.Date, a.Years, a.DaysAway, a.IsToday)).Should().Equal(
            ("Today Rao", new DateOnly(2026, 12, 20), 10, 0, true),
            ("Five Rao", new DateOnly(2026, 12, 25), 5, 5, false),
            ("Wrap Rao", new DateOnly(2027, 1, 3), 3, 14, false));
    }

    [Fact]
    public void A_29_february_joiner_has_the_anniversary_on_28_february_outside_leap_years()
    {
        var today = new DateOnly(2027, 2, 20);
        var anniversaries = PeopleDates.Anniversaries(new[] { Person("Leap", new DateOnly(1990, 5, 5), new DateOnly(2024, 2, 29)) }, today, 30, 10);

        anniversaries.Should().ContainSingle(a => a.Date == new DateOnly(2027, 2, 28) && a.Years == 3);
    }

    [Fact]
    public void The_database_filter_takes_every_month_the_window_touches()
    {
        PeopleDates.MonthsOf(new DateOnly(2026, 12, 20), 30).Should().Equal(12, 1);
        PeopleDates.MonthsOf(new DateOnly(2027, 1, 31), 30).Should().Equal(1, 2, 3);
        PeopleDates.MonthsOf(new DateOnly(2026, 6, 1), 30).Should().Equal(6);
    }
}
