using FluentAssertions;
using Workora.Application.Features.CompanyMoves.Common;
using Xunit;

namespace Workora.Application.UnitTests.Features.CompanyMoves;

public class CompanyMoveRulesTests
{
    private static readonly DateOnly Today = new(2026, 6, 10);
    private static readonly DateOnly Hired = new(2024, 1, 15);
    private const int May2026 = 2026 * 12 + 4;
    private const int June2026 = 2026 * 12 + 5;

    [Fact]
    public void A_move_date_is_after_joining_within_60_days_back_and_30_ahead()
    {
        CompanyMoveRules.DateProblem(Today, Hired, Today, null, "A", null, "B").Should().BeNull();
        CompanyMoveRules.DateProblem(Hired, Hired, Today, null, "A", null, "B").Should().Contain("15 Jan 2024");
        CompanyMoveRules.DateProblem(Today.AddDays(-61), Hired, Today, null, "A", null, "B").Should().Contain("60");
        CompanyMoveRules.DateProblem(Today.AddDays(31), Hired, Today, null, "A", null, "B").Should().Contain("30");
    }

    [Fact]
    public void The_month_of_the_move_must_be_unpaid_in_both_companies()
    {
        CompanyMoveRules.DateProblem(new DateOnly(2026, 6, 1), Hired, Today, May2026, "Alpha", null, "Beta").Should().BeNull();
        CompanyMoveRules.DateProblem(new DateOnly(2026, 6, 5), Hired, Today, June2026, "Alpha", null, "Beta").Should().Contain("June 2026").And.Contain("Alpha");
        CompanyMoveRules.DateProblem(new DateOnly(2026, 6, 5), Hired, Today, null, "Alpha", June2026, "Beta").Should().Contain("Beta");
    }

    [Fact]
    public void The_earliest_date_follows_joining_the_window_and_payroll()
    {
        CompanyMoveRules.EarliestDate(Hired, Today, null, null).Should().Be(Today.AddDays(-60));
        CompanyMoveRules.EarliestDate(new DateOnly(2026, 6, 1), Today, null, null).Should().Be(new DateOnly(2026, 6, 2));
        CompanyMoveRules.EarliestDate(Hired, Today, May2026, null).Should().Be(new DateOnly(2026, 6, 1));
        CompanyMoveRules.EarliestDate(Hired, Today, null, 2026 * 12 + 11).Should().Be(new DateOnly(2027, 1, 1));
    }
}
