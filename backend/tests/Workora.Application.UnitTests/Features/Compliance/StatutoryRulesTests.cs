using System.Text;
using FluentAssertions;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.Handlers;
using Workora.Application.Features.Compliance.Validators;
using Workora.Application.Features.Employees.Commands;
using Workora.Application.Features.Employees.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;

namespace Workora.Application.UnitTests.Features.Compliance;

public class StatutoryRulesTests
{
    private static Employee NewEmployee(string code, DateOnly hired, string? uan = null, string? esic = null, string? pan = null)
    {
        var employee = Employee.Create(1, code, "Asha", "Rao", EmailAddress.Create($"{code.ToLowerInvariant()}@example.com"),
            null, "N" + code, new DateOnly(1990, 1, 1), Gender.Female, MaritalStatus.Single, hired, 1, 1, 1);
        employee.SetStatutoryIds(pan, uan, esic);
        return employee;
    }

    private static Payslip NewPayslip(Employee employee, decimal gross, params (string Code, ComponentType Type, decimal Amount)[] lines)
    {
        var items = lines.Select(l => PayslipItem.Create(0, l.Code, l.Code, l.Type, l.Amount)).ToList();
        var deductions = items.Where(i => i.Type == ComponentType.Deduction).Sum(i => i.Amount);
        var payslip = Payslip.Create(1, 0, employee.EmployeeCode, $"{employee.FirstName} {employee.LastName}", gross, deductions, gross - deductions, items);
        typeof(Payslip).GetProperty(nameof(Payslip.Employee))!.SetValue(payslip, employee);
        return payslip;
    }

    private static PayrollRun Run(PayrollStatus status, params Payslip[] payslips)
    {
        var run = PayrollRun.Create(1, 11, 2026);
        run.SetPayslips(payslips);
        typeof(PayrollRun).GetProperty(nameof(PayrollRun.Status))!.SetValue(run, status);
        return run;
    }

    [Theory]
    [InlineData(12000, 12000, 1000, 440)]   // under the ceiling: EPS 8.33%, rest of 12% to EPF
    [InlineData(15000, 15000, 1250, 550)]   // at the ceiling
    [InlineData(30000, 15000, 1250, 2350)]  // EPS capped at 1250, EPF gets 3600 - 1250
    public void Employer_pf_splits_pension_and_epf(decimal wages, decimal epsWages, decimal eps, decimal difference)
    {
        var result = StatutoryRules.EmployerPf(wages);
        result.EpsWages.Should().Be(epsWages);
        result.Eps.Should().Be(eps);
        result.Difference.Should().Be(difference);
        (result.Eps + result.Difference).Should().Be(StatutoryRules.Rupees(wages * 0.12m));
    }

    [Fact]
    public void Employer_esi_is_325_basis_points_of_gross_rounded_to_rupees()
    {
        StatutoryRules.EmployerEsi(20000m).Should().Be(650m);
        StatutoryRules.EmployerEsi(18450m).Should().Be(600m); // 599.625
    }

    [Fact]
    public void Report_reads_codes_and_counts_missing_numbers()
    {
        var withUan = NewEmployee("E1", new DateOnly(2024, 1, 1), uan: "100000000001", pan: "ABCDE1234F");
        var noIds = NewEmployee("E2", new DateOnly(2024, 1, 1));
        var run = Run(PayrollStatus.Approved,
            NewPayslip(withUan, 40000m, ("BASIC", ComponentType.Earning, 20000m), ("PF", ComponentType.Deduction, 2400m), ("TDS", ComponentType.Deduction, 1500m), ("PT", ComponentType.Deduction, 200m)),
            NewPayslip(noIds, 18000m, ("BASIC", ComponentType.Earning, 9000m), ("PF", ComponentType.Deduction, 1080m), ("ESI", ComponentType.Deduction, 135m), ("TDS", ComponentType.Deduction, 100m)));

        var report = StatutoryRules.BuildReport(11, 2026, [run]);

        report.IsFinal.Should().BeTrue();
        report.EmployeeCount.Should().Be(2);
        report.PfEmployee.Should().Be(3480m);
        report.PfEmployerEps.Should().Be(1250m + 750m);       // 15000 cap, then 9000 * 8.33%
        report.PfEmployerDifference.Should().Be(1150m + 330m); // 2400-1250, 1080-750
        report.EsiEmployee.Should().Be(135m);
        report.EsiEmployer.Should().Be(585m);
        report.ProfessionalTax.Should().Be(200m);
        report.Tds.Should().Be(1600m);
        report.MissingUan.Should().Be(1);
        report.MissingEsicNumber.Should().Be(1);
        report.MissingPan.Should().Be(1);
        report.TotalRemittance.Should().Be(3480m + 2000m + 1480m + 135m + 585m + 200m + 1600m);
    }

    [Fact]
    public void Report_has_no_rows_until_payroll_is_approved()
    {
        var e = NewEmployee("E1", new DateOnly(2024, 1, 1), uan: "100000000001");
        var report = StatutoryRules.BuildReport(11, 2026, [Run(PayrollStatus.Calculated,
            NewPayslip(e, 30000m, ("PF", ComponentType.Deduction, 1800m)))]);

        report.IsFinal.Should().BeFalse();
        report.PayrollStatus.Should().Be(PayrollStatus.Calculated);
        report.Rows.Should().BeEmpty();
        StatutoryRules.BuildReport(11, 2026, []).PayrollRunId.Should().BeNull();
    }

    [Fact]
    public void A_month_run_branch_by_branch_is_filed_once_every_branch_run_is_approved()
    {
        var pune = NewEmployee("E1", new DateOnly(2024, 1, 1), uan: "100000000001");
        var mumbai = NewEmployee("E2", new DateOnly(2024, 1, 1), uan: "100000000002");
        var puneRun = Run(PayrollStatus.Approved, NewPayslip(pune, 20000m, ("PF", ComponentType.Deduction, 1200m)));
        var mumbaiRun = Run(PayrollStatus.Calculated, NewPayslip(mumbai, 30000m, ("PF", ComponentType.Deduction, 1800m)));
        mumbaiRun.Uuid = FakeEntityIdResolver.Uuid(8);

        var waiting = StatutoryRules.BuildReport(11, 2026, [puneRun, mumbaiRun]);

        waiting.IsFinal.Should().BeFalse();
        waiting.PayrollRunId.Should().Be(FakeEntityIdResolver.Uuid(8), "the run still waiting is the one to open");
        waiting.PayrollStatus.Should().Be(PayrollStatus.Calculated);
        waiting.Rows.Should().BeEmpty();

        typeof(PayrollRun).GetProperty(nameof(PayrollRun.Status))!.SetValue(mumbaiRun, PayrollStatus.Approved);
        var filed = StatutoryRules.BuildReport(11, 2026, [puneRun, mumbaiRun]);

        filed.IsFinal.Should().BeTrue();
        filed.EmployeeCount.Should().Be(2);
        filed.PfEmployee.Should().Be(3000m);
    }

    [Fact]
    public void Ecr_lists_pf_members_with_ncp_days()
    {
        var joined = NewEmployee("E1", new DateOnly(2026, 11, 11), uan: "100000000001");
        var report = StatutoryRules.BuildReport(11, 2026, [Run(PayrollStatus.Approved,
            NewPayslip(joined, 20000m, ("BASIC", ComponentType.Earning, 10000m), ("PF", ComponentType.Deduction, 1200m)))]);

        var result = ExportStatutoryReturnQueryHandler.BuildEcr(report);

        result.IsSuccess.Should().BeTrue();
        var text = Encoding.UTF8.GetString(Convert.FromBase64String(result.Data!.FileContentBase64));
        text.Should().Be("100000000001#~#ASHA RAO#~#20000#~#10000#~#10000#~#10000#~#1200#~#833#~#367#~#10#~#0\n");
        result.Data.FileName.Should().Be("EPF_ECR_2026_11.txt");
    }

    [Fact]
    public void Ecr_refuses_when_a_member_has_no_uan()
    {
        var e = NewEmployee("E7", new DateOnly(2024, 1, 1));
        var report = StatutoryRules.BuildReport(11, 2026, [Run(PayrollStatus.Approved,
            NewPayslip(e, 20000m, ("BASIC", ComponentType.Earning, 10000m), ("PF", ComponentType.Deduction, 1200m)))]);

        var result = ExportStatutoryReturnQueryHandler.BuildEcr(report);

        result.IsSuccess.Should().BeFalse();
        result.Message.Should().Contain("E7");
    }

    [Fact]
    public void Esic_file_marks_employees_who_left_in_the_month()
    {
        var left = NewEmployee("E1", new DateOnly(2024, 1, 1), esic: "1234567890");
        left.Terminate(new DateOnly(2026, 11, 20), "Resigned");
        var report = StatutoryRules.BuildReport(11, 2026, [Run(PayrollStatus.Disbursed,
            NewPayslip(left, 14000m, ("ESI", ComponentType.Deduction, 105m)))]);

        var result = ExportStatutoryReturnQueryHandler.BuildEsic(report);

        result.IsSuccess.Should().BeTrue();
        var lines = Encoding.UTF8.GetString(Convert.FromBase64String(result.Data!.FileContentBase64)).Split('\n');
        lines[1].Should().Be("1234567890,ASHA RAO,20,14000,2,20/11/2026");
    }

    [Theory]
    [InlineData("abcde1234f", "100000000001", "1234567890", true)]
    [InlineData(" ", "", null, true)]
    [InlineData("ABCD1234F", null, null, false)]
    [InlineData(null, "12345", null, false)]
    [InlineData(null, null, "12345678901234567", true)]
    [InlineData(null, null, "123456789012", false)]
    public void Statutory_numbers_are_checked(string? pan, string? uan, string? esic, bool valid)
    {
        var result = new SetStatutoryIdsCommandValidator().Validate(new SetStatutoryIdsCommand(FakeEntityIdResolver.Uuid(1), pan, uan, esic));
        result.IsValid.Should().Be(valid);
    }

    [Theory]
    [InlineData(150000, 25000, 200000, true)]
    [InlineData(150001, 0, 0, false)]
    [InlineData(0, 100001, 0, false)]
    [InlineData(0, 0, 200001, false)]
    [InlineData(-1, 0, 0, false)]
    public void Declaration_amounts_respect_section_limits(decimal c80, decimal d80, decimal homeLoan, bool valid)
    {
        var result = new SubmitMyTaxDeclarationCommandValidator().Validate(
            new SubmitMyTaxDeclarationCommand(2026, TaxRegime.Old, c80, d80, 0, homeLoan, 0));
        result.IsValid.Should().Be(valid);
    }

    [Fact]
    public void Rejecting_a_declaration_needs_a_comment()
    {
        var validator = new ReviewTaxDeclarationCommandValidator();
        validator.Validate(new ReviewTaxDeclarationCommand(FakeEntityIdResolver.Uuid(1), false, " ")).IsValid.Should().BeFalse();
        validator.Validate(new ReviewTaxDeclarationCommand(FakeEntityIdResolver.Uuid(1), false, "Attach rent receipts")).IsValid.Should().BeTrue();
        validator.Validate(new ReviewTaxDeclarationCommand(FakeEntityIdResolver.Uuid(1), true, null)).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Tax_year_runs_april_to_march()
    {
        TaxYear.For(new DateOnly(2027, 3, 31)).Should().Be(2026);
        TaxYear.For(new DateOnly(2026, 4, 1)).Should().Be(2026);
        TaxYear.Months(2026).First().Should().Be((2026, 4));
        TaxYear.Months(2026).Last().Should().Be((2027, 3));
        TaxYear.PeriodRange(2026).Should().Be((2026 * 12 + 4, 2027 * 12 + 3));
    }
}
