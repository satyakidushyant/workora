using FluentAssertions;
using Workora.Application.Features.SalaryRevisions.Common;
using Workora.Domain.Enums;
using Xunit;

namespace Workora.Application.UnitTests.Features.SalaryRevisions;

public class SalaryRevisionRulesTests
{
    [Theory]
    [InlineData(33_333, SalaryRevisionKind.Percentage, 10, 36_666)]
    [InlineData(25_000, SalaryRevisionKind.Percentage, 12.5, 28_125)]
    [InlineData(25_000, SalaryRevisionKind.Percentage, -10, 22_500)]
    [InlineData(25_000, SalaryRevisionKind.Amount, 2_500.50, 27_500.50)]
    [InlineData(25_000, SalaryRevisionKind.Amount, -5_000, 20_000)]
    public void The_new_salary_rounds_a_percentage_to_whole_rupees(decimal current, SalaryRevisionKind kind, decimal value, decimal expected) =>
        SalaryRevisionRules.NewSalary(current, kind, value).Should().Be(expected);

    [Fact]
    public void The_first_open_day_follows_the_last_paid_month()
    {
        SalaryRevisionRules.FirstOpenDay(2026 * 12 + 2).Should().Be(new DateOnly(2026, 4, 1));
        SalaryRevisionRules.FirstOpenDay(2026 * 12 + 11).Should().Be(new DateOnly(2027, 1, 1));
        SalaryRevisionRules.FirstOpenDay(null).Should().Be(DateOnly.MinValue);
        SalaryRevisionRules.MonthName(2026 * 12 + 2).Should().Be("March 2026");
        SalaryRevisionRules.ChangePercent(30_000m, 33_000m).Should().Be(10m);
    }
}
