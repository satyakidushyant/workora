using FluentAssertions;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Payheads.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Xunit;

namespace Workora.Application.UnitTests.Features.Payroll;

public class StatutoryWagesTests
{
    private static readonly PayrollCalculator.ComponentInput[] Components =
    {
        new("HRA", "HRA", ComponentType.Earning, CalculationType.PercentageOfBasic, 40m, null, IsPfWage: false, IsEsiWage: true),
        new("Special", "SPECIAL", ComponentType.Earning, CalculationType.Formula, 0m, "MAX(0, 40000 - BASIC - HRA)", IsPfWage: true, IsEsiWage: true),
        new("Washing", "WASH", ComponentType.Earning, CalculationType.Fixed, 500m, null, IsPfWage: false, IsEsiWage: false),
        new("Incentive", "INC", ComponentType.Earning, CalculationType.PercentageOfGross, 10m, null, IsPfWage: false, IsEsiWage: true),
        new("PF", "PF", ComponentType.Deduction, CalculationType.Formula, 0m, "MIN(PF_WAGES * 0.12, 1800)"),
        new("ESI", "ESI", ComponentType.Deduction, CalculationType.Formula, 0m, "IF(ESI_WAGES > 21000, 0, ROUND(ESI_WAGES * 0.0075, 2))")
    };

    [Fact]
    public void Works_out_pf_and_esi_wages_from_the_flagged_earnings_and_lets_deductions_use_them()
    {
        var r = PayrollCalculator.Calculate(10_000m, Components, 30m, 30);

        // Basic 10,000, HRA 4,000, washing 500, special 26,000, incentive 4,050.
        r.Gross.Should().Be(44_550m);
        r.PfWages.Should().Be(36_000m);
        r.EsiWages.Should().Be(44_050m);
        r.Lines.Single(l => l.Code == "PF").Amount.Should().Be(1_800m);
        r.Lines.Single(l => l.Code == "ESI").Amount.Should().Be(0m);

        var low = PayrollCalculator.Calculate(10_000m, Components.Where(c => c.Code != "SPECIAL" && c.Code != "INC"), 30m, 30);
        low.PfWages.Should().Be(10_000m);
        low.EsiWages.Should().Be(14_000m);
        low.Lines.Single(l => l.Code == "ESI").Amount.Should().Be(105m);
    }

    [Fact]
    public void Without_flags_pf_wages_are_the_basic_and_esi_wages_every_earning()
    {
        var r = PayrollCalculator.Calculate(20_000m, new[]
        {
            new PayrollCalculator.ComponentInput("HRA", "HRA", ComponentType.Earning, CalculationType.PercentageOfBasic, 50m)
        }, 15m, 30);

        r.PfWages.Should().Be(10_000m);
        r.EsiWages.Should().Be(15_000m);
    }

    [Fact]
    public void Deduction_formulas_may_use_the_wages_and_earnings_may_not()
    {
        PayFormula.Problem("PF_WAGES * 0.12", PayFormula.AlwaysKnown.Concat(PayFormula.DeductionOnly), true).Should().BeNull();
        PayFormula.Problem("PF_WAGES * 0.12", PayFormula.AlwaysKnown, false).Should()
            .Be(string.Format(PayFormulaMessages.UnknownNameFormat, "PF_WAGES", string.Empty));
        PayFormula.StructureProblems(new[]
        {
            new PayFormula.Line("ESI", ComponentType.Deduction, CalculationType.Formula, "ESI_WAGES * 0.0075"),
            new PayFormula.Line("X", ComponentType.Earning, CalculationType.Formula, "ESI_WAGES")
        }).Select(p => p.Index).Should().Equal(1);
    }

    [Fact]
    public void Returns_use_the_kept_wages_and_older_payslips_the_basic_and_gross()
    {
        PayslipItem Item(string code, ComponentType type, decimal amount) => PayslipItem.Create(0, code, code, type, amount);
        var items = new[]
        {
            Item("BASIC", ComponentType.Earning, 10_000m), Item("SPECIAL", ComponentType.Earning, 8_000m),
            Item("PF", ComponentType.Deduction, 1_800m), Item("ESI", ComponentType.Deduction, 135m)
        };

        var kept = StatutoryRules.BuildRow(Payslip.Create(1, 1, "E1", "Asha", 18_000m, 1_935m, 16_065m, items, 30m, 0m, 15_000m, 17_500m), 11, 2026);
        kept.EpfWages.Should().Be(15_000m);
        kept.EsiWages.Should().Be(17_500m);
        kept.EsiEmployer.Should().Be(StatutoryRules.EmployerEsi(17_500m));

        var older = StatutoryRules.BuildRow(Payslip.Create(1, 1, "E1", "Asha", 18_000m, 1_935m, 16_065m, items), 11, 2026);
        older.EpfWages.Should().Be(10_000m);
        older.EsiWages.Should().Be(18_000m);
    }

    [Fact]
    public void A_reimbursement_cannot_count_as_wages_and_new_payheads_count_towards_esi_by_default()
    {
        var f = new PayheadFields("LTA", "Leave travel", ComponentType.Earning, PayheadCategory.Reimbursement, CalculationType.Fixed, 0m, false,
            IsEsiWage: true);
        PayheadRules.Check(Array.Empty<Payhead>(), f, null).Should().Be(new PayheadProblem("isEsiWage", PayheadMessages.ReimbursementNotWages));

        Payhead.Create(1, "HRA", "HRA", ComponentType.Earning, PayheadCategory.Fixed, CalculationType.Fixed, 0m, true).IsEsiWage.Should().BeTrue();
        Payhead.Create(1, "LTA", "LTA", ComponentType.Earning, PayheadCategory.Reimbursement, CalculationType.Fixed, 0m, false).IsEsiWage.Should().BeFalse();
        Payhead.Create(1, "PF", "PF", ComponentType.Deduction, PayheadCategory.Statutory, CalculationType.Fixed, 0m, false, null, true, true)
            .Should().Match<Payhead>(p => !p.IsPfWage && !p.IsEsiWage);
        PayheadDefaults.All.Where(d => d.IsEsiWage).Select(d => d.Code).Should().BeEquivalentTo("HRA", "CONVEYANCE", "MEDICAL", "SPECIAL", "BONUS");
    }
}
