using FluentAssertions;
using Workora.Application.Features.Exits.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Exits;

public class ExitRulesTests
{
    private static readonly DateOnly Today = new(2026, 6, 10);
    private static readonly DateTimeOffset Now = new(2026, 6, 10, 6, 0, 0, TimeSpan.Zero);

    private static Employee Person()
    {
        var e = (Employee)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Employee));
        typeof(Employee).GetProperty("FirstName")!.SetValue(e, "Asha");
        typeof(Employee).GetProperty("LastName")!.SetValue(e, "K");
        typeof(Employee).GetProperty("HireDate")!.SetValue(e, new DateOnly(2024, 1, 15));
        return e;
    }

    [Fact]
    public void A_last_working_day_must_be_after_joining_within_180_days_and_not_past_for_the_employee()
    {
        var asha = Person();
        ExitRules.LastDayProblem(asha, Today, Today, mayBePast: false).Should().BeNull();
        ExitRules.LastDayProblem(asha, Today.AddDays(-1), Today, mayBePast: false).Should().Be(ExitMessages.DateInPast);
        ExitRules.LastDayProblem(asha, Today.AddDays(-1), Today, mayBePast: true).Should().BeNull();
        ExitRules.LastDayProblem(asha, new DateOnly(2024, 1, 14), Today, mayBePast: true).Should().Contain("15 Jan 2024");
        ExitRules.LastDayProblem(asha, Today.AddDays(181), Today, mayBePast: false).Should().Contain("180");
    }

    [Fact]
    public void An_exit_completes_only_once_the_steps_are_done_the_assets_back_and_the_day_reached()
    {
        var exit = EmployeeExit.Start(3, 2, ExitType.Termination, Today, "Misconduct", "Hana K", Now);
        exit.Items.Should().HaveCount(EmployeeExit.DefaultSteps.Count);

        ExitRules.CompleteBlockedBy(exit, 0, Today).Should().Contain("5 step(s)");
        foreach (var i in exit.Items) i.Mark(true, "Hana K", null, Now);
        ExitRules.CompleteBlockedBy(exit, 2, Today).Should().Contain("2 asset(s)");
        ExitRules.CompleteBlockedBy(exit, 0, Today.AddDays(-1)).Should().Contain("10 Jun 2026");
        ExitRules.CompleteBlockedBy(exit, 0, Today).Should().BeNull();

        var resignation = EmployeeExit.Resign(3, 2, Today, "Moving", "Asha K", Now);
        ExitRules.CompleteBlockedBy(resignation, 0, Today).Should().Be(ExitMessages.NotInClearance);
    }
}
