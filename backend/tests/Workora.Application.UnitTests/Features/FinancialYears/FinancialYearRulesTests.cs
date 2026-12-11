using FluentAssertions;
using Xunit;
using Workora.Application.Features.FinancialYears.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.FinancialYears;

public class FinancialYearRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);

    internal static FinancialYear Year(int id, int startYear, bool current = false, bool closed = false, int months = 12)
    {
        var start = new DateOnly(startYear, 4, 1);
        var y = FinancialYear.Create(3, FinancialYearRules.DefaultName(start, start.AddMonths(months).AddDays(-1)), start, start.AddMonths(months).AddDays(-1), current);
        y.Id = id;
        y.Uuid = FakeEntityIdResolver.Uuid(id);
        if (closed) y.Close();
        return y;
    }

    [Fact]
    public void Names_and_months()
    {
        FinancialYearRules.DefaultName(new DateOnly(2026, 4, 1), new DateOnly(2027, 3, 31)).Should().Be("FY 2026-27");
        FinancialYearRules.DefaultName(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)).Should().Be("FY 2026");
        FinancialYearRules.DefaultName(new DateOnly(2099, 4, 1), new DateOnly(2100, 3, 31)).Should().Be("FY 2099-00");
        FinancialYearRules.Months(new DateOnly(2026, 4, 1), new DateOnly(2027, 3, 31)).Should().Be(12);
    }

    [Theory]
    [InlineData(2026, 4, 1, 2027, 3, 31, null)]
    [InlineData(2026, 4, 2, 2027, 3, 31, FinancialYearMessages.StartFirstOfMonth)]
    [InlineData(2026, 4, 1, 2027, 3, 30, FinancialYearMessages.EndLastOfMonth)]
    [InlineData(2026, 4, 1, 2026, 3, 31, FinancialYearMessages.EndAfterStart)]
    [InlineData(2026, 1, 1, 2027, 3, 31, null)]
    [InlineData(2026, 1, 1, 2027, 4, 30, FinancialYearMessages.TooLong)]
    [InlineData(2028, 2, 1, 2028, 2, 29, null)]
    public void Dates_are_whole_months_up_to_fifteen(int sy, int sm, int sd, int ey, int em, int ed, string? problem) =>
        FinancialYearRules.CheckDates(new DateOnly(sy, sm, sd), new DateOnly(ey, em, ed)).Should().Be(problem);

    [Fact]
    public void Overlaps_and_names_are_found()
    {
        var years = new[] { Year(1, 2025), Year(2, 2026) };
        FinancialYearRules.Overlap(years, new DateOnly(2027, 3, 1), new DateOnly(2028, 2, 29), null)!.Id.Should().Be(2);
        FinancialYearRules.Overlap(years, new DateOnly(2027, 4, 1), new DateOnly(2028, 3, 31), null).Should().BeNull();
        FinancialYearRules.Overlap(years, new DateOnly(2026, 4, 1), new DateOnly(2027, 3, 31), 2).Should().BeNull();
        FinancialYearRules.SameName(years, " fy 2026-27 ", null)!.Id.Should().Be(2);
        FinancialYearRules.SameName(years, "FY 2026-27", 2).Should().BeNull();
    }

    [Fact]
    public void Statuses()
    {
        FinancialYearRules.Status(Year(1, 2024, closed: true), Today).Should().Be(FinancialYearLimits.Closed);
        FinancialYearRules.Status(Year(2, 2026, current: true), Today).Should().Be(FinancialYearLimits.Current);
        FinancialYearRules.Status(Year(3, 2025), Today).Should().Be(FinancialYearLimits.Ended);
        FinancialYearRules.Status(Year(4, 2027), Today).Should().Be(FinancialYearLimits.Upcoming);
        FinancialYearRules.Status(Year(5, 2026), Today).Should().Be(FinancialYearLimits.Open);
    }

    [Fact]
    public void Years_close_in_order_after_they_end()
    {
        var y24 = Year(1, 2024); var y25 = Year(2, 2025, current: true); var y26 = Year(3, 2026);
        var years = new[] { y24, y25, y26 };
        FinancialYearRules.CloseProblem(years, y26, Today).Should().Be(FinancialYearMessages.NotEnded);
        FinancialYearRules.CloseProblem(years, y25, Today).Should().Be(string.Format(FinancialYearMessages.EarlierOpenFormat, "FY 2024-25"));
        FinancialYearRules.CloseProblem(years, y24, Today).Should().BeNull();
        y24.Close();
        FinancialYearRules.CloseProblem(years, y25, Today).Should().BeNull("the next year takes over as current");
        FinancialYearRules.CloseProblem(years, y24, Today).Should().Be(FinancialYearMessages.AlreadyClosed);
    }

    [Fact]
    public void The_current_year_needs_a_next_year_to_close()
    {
        var y25 = Year(1, 2025, current: true);
        FinancialYearRules.CloseProblem(new[] { y25 }, y25, Today).Should().Be(FinancialYearMessages.NextNeeded);
        FinancialYearRules.Next(new[] { y25, Year(2, 2026) }, y25)!.Id.Should().Be(2);
    }

    [Fact]
    public void Years_reopen_newest_first()
    {
        var y24 = Year(1, 2024, closed: true); var y25 = Year(2, 2025, closed: true);
        var years = new[] { y24, y25 };
        FinancialYearRules.ReopenProblem(years, y24).Should().Be(string.Format(FinancialYearMessages.LaterClosedFormat, "FY 2025-26"));
        FinancialYearRules.ReopenProblem(years, y25).Should().BeNull();
        FinancialYearRules.ReopenProblem(years, Year(3, 2026)).Should().Be(FinancialYearMessages.NotClosed);
    }

    [Fact]
    public void Current_and_closed_years_cannot_be_removed()
    {
        FinancialYearRules.DeleteProblem(Year(1, 2026, current: true)).Should().Be(FinancialYearMessages.CurrentCannotBeDeleted);
        FinancialYearRules.DeleteProblem(Year(2, 2024, closed: true)).Should().Be(FinancialYearMessages.ClosedCannotBeDeleted);
        FinancialYearRules.DeleteProblem(Year(3, 2027)).Should().BeNull();
    }

    [Fact]
    public void Actions_follow_the_rules_and_need_manage()
    {
        var y26 = Year(1, 2026, current: true);
        FinancialYearRules.Actions(new[] { y26 }, y26, Today, false).Should().Be(new FinancialYearActions(false, false, false, false, false));
        FinancialYearRules.Actions(new[] { y26 }, y26, Today, true).Should().Be(new FinancialYearActions(true, false, false, false, false));
    }

    [Fact]
    public void The_suggested_year_follows_the_latest_or_contains_today()
    {
        FinancialYearRules.Suggested(new[] { Year(1, 2026) }, 4, Today).Should().Be((new DateOnly(2027, 4, 1), new DateOnly(2028, 3, 31)));
        FinancialYearRules.Suggested(Array.Empty<FinancialYear>(), 4, Today).Should().Be((new DateOnly(2026, 4, 1), new DateOnly(2027, 3, 31)));
        FinancialYearRules.Suggested(Array.Empty<FinancialYear>(), 1, Today).Should().Be((new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)));
        FinancialYearRules.Suggested(Array.Empty<FinancialYear>(), 0, new DateOnly(2026, 2, 1)).Should().Be((new DateOnly(2025, 4, 1), new DateOnly(2026, 3, 31)));
    }

    [Fact]
    public void Today_is_the_India_date() =>
        FinancialYearRules.Today(new DateTimeOffset(2026, 3, 31, 19, 0, 0, TimeSpan.Zero)).Should().Be(new DateOnly(2026, 4, 1));
}
