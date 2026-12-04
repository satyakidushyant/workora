using FluentAssertions;
using Workora.Application.Features.Payheads.Commands;
using Workora.Application.Features.Payheads.Common;
using Workora.Application.Features.Payheads.Validators;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Payheads;

public class PayheadRulesTests
{
    internal static Payhead Head(int id, string code, string name, ComponentType type = ComponentType.Earning)
    {
        var p = Payhead.Create(3, code, name, type, PayheadCategory.Fixed, CalculationType.Fixed, 100m, true);
        p.Id = id;
        return p;
    }

    private static PayheadFields Fields(string code, string name, ComponentType type = ComponentType.Earning,
        PayheadCategory category = PayheadCategory.Fixed) =>
        new(PayheadRules.Normalize(code), name, type, category, CalculationType.Fixed, 0m, true);

    [Theory]
    [InlineData("hra", null)]
    [InlineData("  ", PayheadMessages.EnterCode)]
    [InlineData("HR A", PayheadMessages.CodeCharacters)]
    [InlineData("basic", PayheadMessages.BasicReserved)]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU", PayheadMessages.CodeTooLong)]
    public void Codes_are_letters_digits_and_underscores_but_not_BASIC(string code, string? problem) =>
        PayheadRules.CodeProblem(code).Should().Be(problem);

    [Fact]
    public void Codes_and_names_are_unique_in_the_company_ignoring_case()
    {
        var all = new[] { Head(1, "HRA", "House rent allowance") };

        PayheadRules.Check(all, Fields("hra", "Other"), null)!.Field.Should().Be("code");
        PayheadRules.Check(all, Fields("HRA2", "house RENT allowance"), null)!.Field.Should().Be("name");
        PayheadRules.Check(all, Fields("hra", "House rent allowance"), 1).Should().BeNull();
    }

    [Fact]
    public void Statutory_codes_are_deductions_and_reimbursements_are_earnings()
    {
        PayheadRules.Check(Array.Empty<Payhead>(), Fields("pf", "Provident fund"), null)!.Message
            .Should().Be(string.Format(PayheadMessages.StatutoryIsDeductionFormat, "PF"));
        PayheadRules.Check(Array.Empty<Payhead>(), Fields("PF", "Provident fund", ComponentType.Deduction), null).Should().BeNull();
        PayheadRules.Check(Array.Empty<Payhead>(), Fields("TRAVEL", "Travel", ComponentType.Deduction, PayheadCategory.Reimbursement), null)!
            .Message.Should().Be(PayheadMessages.ReimbursementIsEarning);
        PayheadRules.IsStatutory("esi").Should().BeTrue();
        PayheadRules.IsStatutory("HRA").Should().BeFalse();
    }

    [Fact]
    public void The_usual_payheads_pass_the_rules_together()
    {
        var all = new List<Payhead>();
        foreach (var d in PayheadDefaults.All)
        {
            PayheadRules.CodeProblem(d.Code).Should().BeNull();
            PayheadRules.Check(all, d, null).Should().BeNull();
            all.Add(Head(all.Count + 1, d.Code, d.Name, d.Type));
        }
        PayheadDefaults.All.Where(d => PayheadRules.IsStatutory(d.Code)).Select(d => d.Code).Should().BeEquivalentTo("PF", "ESI", "PT", "TDS");
    }

    [Fact]
    public void Percentages_are_at_most_100()
    {
        var v = new CreatePayheadCommandValidator();
        v.Validate(new CreatePayheadCommand("HRA", "HRA", ComponentType.Earning, PayheadCategory.Fixed, CalculationType.PercentageOfBasic, 101m))
            .Errors.Should().Contain(e => e.ErrorMessage == PayheadMessages.PercentTooLarge);
        v.Validate(new CreatePayheadCommand("CONV", "Conveyance", ComponentType.Earning, PayheadCategory.Fixed, CalculationType.Fixed, 1600m))
            .IsValid.Should().BeTrue();
        v.Validate(new CreatePayheadCommand("X", "", (ComponentType)9, PayheadCategory.Fixed, CalculationType.Fixed, -1m))
            .Errors.Select(e => e.ErrorMessage).Should().Contain(new[] { PayheadMessages.EnterName, PayheadMessages.ChooseType, PayheadMessages.ZeroOrMore });
    }
}
