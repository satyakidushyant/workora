using FluentAssertions;
using Moq;
using Xunit;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.Handlers;
using Workora.Application.Features.Payroll.Queries;
using Workora.Application.Features.Payroll.Validators;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Payroll;

public class ConsolidatedPayrollTests
{
    private static readonly ConsolidatedCompanyRow[] Companies = { new(1, "Acme", FakeEntityIdResolver.Uuid(1)), new(2, "Beta", FakeEntityIdResolver.Uuid(2)) };

    private static ConsolidatedPayslipRow Slip(int run, decimal gross, decimal pfEmployee = 0, decimal esiEmployee = 0, decimal? pfWages = null,
        decimal? esiWages = null, decimal basic = 0, decimal reimbursement = 0) =>
        new(run, gross, 100m, gross - 100m, pfWages, esiWages, basic, reimbursement, pfEmployee, esiEmployee);

    [Fact]
    public void The_employer_pays_PF_and_ESI_only_when_the_employee_does()
    {
        var both = ConsolidatedPayroll.Figures(Slip(1, 20000m, pfEmployee: 1800m, esiEmployee: 150m, pfWages: 15000m, esiWages: 20000m));
        both.EmployerPf.Should().Be(1800m);
        both.EmployerEsi.Should().Be(650m);
        both.Cost.Should().Be(20000m + 1800m + 650m);
        both.Payslips.Should().Be(1);

        var none = ConsolidatedPayroll.Figures(Slip(1, 90000m, pfWages: 15000m, esiWages: 90000m));
        none.EmployerPf.Should().Be(0m);
        none.EmployerEsi.Should().Be(0m);
        none.Cost.Should().Be(90000m);
    }

    [Fact]
    public void Older_payslips_without_kept_wages_use_basic_and_gross_less_reimbursements()
    {
        var f = ConsolidatedPayroll.Figures(Slip(1, 21000m, pfEmployee: 1200m, esiEmployee: 150m, basic: 10000m, reimbursement: 1000m));
        f.EmployerPf.Should().Be(1200m);
        f.EmployerEsi.Should().Be(650m);
    }

    [Fact]
    public void Every_month_and_company_is_shown_and_only_approved_and_paid_runs_count()
    {
        var runs = new[]
        {
            new ConsolidatedRunRow(10, 1, 2026, 4, PayrollStatus.Disbursed, PayrollRunType.Regular),
            new ConsolidatedRunRow(11, 1, 2026, 4, PayrollStatus.Approved, PayrollRunType.OffCycle),
            new ConsolidatedRunRow(12, 2, 2026, 5, PayrollStatus.Calculated, PayrollRunType.Regular),
            new ConsolidatedRunRow(13, 2, 2026, 6, PayrollStatus.Approved, PayrollRunType.Regular),
            new ConsolidatedRunRow(14, 9, 2026, 6, PayrollStatus.Approved, PayrollRunType.Regular),
        };
        var slips = new[] { Slip(10, 50000m), Slip(10, 30000m), Slip(11, 5000m), Slip(12, 99999m), Slip(13, 40000m), Slip(14, 77777m) };
        var view = ConsolidatedPayroll.Build(Companies, runs, slips, new DateOnly(2026, 4, 1), new DateOnly(2026, 6, 1));

        view.From.Should().Be("2026-04");
        view.To.Should().Be("2026-06");
        view.Months.Select(m => m.Month).Should().Equal("2026-04", "2026-05", "2026-06");
        view.Months.Should().OnlyContain(m => m.Companies.Count == 2);

        var april = view.Months[0].Companies.First(c => c.CompanyId == FakeEntityIdResolver.Uuid(1));
        april.Figures.Gross.Should().Be(85000m);
        april.Figures.Payslips.Should().Be(3);
        april.HasOffCycle.Should().BeTrue();

        var may = view.Months[1].Companies.First(c => c.CompanyId == FakeEntityIdResolver.Uuid(2));
        may.Figures.Gross.Should().Be(0m, "a calculated run is not approved yet");
        may.PendingRuns.Should().Be(1);

        view.Companies.Select(c => c.Name).Should().Equal("Acme", "Beta");
        view.Companies[1].Total.Gross.Should().Be(40000m);
        view.Companies[1].PendingRuns.Should().Be(1);
        view.Total.Gross.Should().Be(125000m, "the run of a company not shown is left out");
        view.Total.Net.Should().Be(125000m - 4 * 100m);
        view.PendingRuns.Should().Be(1);
    }

    [Theory]
    [InlineData(2026, 12, 8, "2026-04", "2026-12")]
    [InlineData(2027, 2, 10, "2026-04", "2027-02")]
    [InlineData(2027, 4, 1, "2027-04", "2027-04")]
    public void By_default_the_view_runs_from_April_to_this_month_India_time(int year, int month, int day, string from, string to)
    {
        var (f, t) = ConsolidatedPayroll.Range(null, null, new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero));
        f.ToString("yyyy-MM").Should().Be(from);
        t.ToString("yyyy-MM").Should().Be(to);
    }

    [Fact]
    public void India_time_decides_the_current_month()
    {
        var (_, t) = ConsolidatedPayroll.Range(null, null, new DateTimeOffset(2026, 11, 30, 20, 0, 0, TimeSpan.Zero));
        t.Should().Be(new DateOnly(2026, 12, 1));
    }

    [Theory]
    [InlineData("2026-04", "2026-03", ConsolidatedPayrollMessages.RangeBackwards)]
    [InlineData("2025-01", "2027-01", ConsolidatedPayrollMessages.RangeTooLong)]
    [InlineData("2026-4", null, ConsolidatedPayrollMessages.MonthInvalid)]
    [InlineData(null, "April", ConsolidatedPayrollMessages.MonthInvalid)]
    public void Months_are_checked(string? from, string? to, string message)
    {
        var result = new GetConsolidatedPayrollQueryValidator().Validate(new GetConsolidatedPayrollQuery(from, to));
        result.Errors.Select(e => e.ErrorMessage).Should().Contain(message);
    }

    [Fact]
    public void Twenty_four_months_are_allowed()
    {
        new GetConsolidatedPayrollQueryValidator().Validate(new GetConsolidatedPayrollQuery("2025-01", "2026-12")).IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Every_allowed_company_is_read_and_a_backwards_default_is_refused()
    {
        var reader = new Mock<IConsolidatedPayrollReader>();
        reader.Setup(r => r.CompaniesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync(Companies);
        reader.Setup(r => r.RunsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new ConsolidatedRunRow(5, 1, 2026, 5, PayrollStatus.Draft, PayrollRunType.Regular) });
        reader.Setup(r => r.PayslipsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<ConsolidatedPayslipCodes>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ConsolidatedPayslipRow>());
        var tenant = new Mock<ITenantContext>();
        tenant.SetupGet(t => t.HasTenant).Returns(true);
        tenant.SetupGet(t => t.AllowedCompanyIds).Returns(new[] { 1, 2 });
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(c => c.UtcNow).Returns(new DateTimeOffset(2026, 12, 8, 6, 0, 0, TimeSpan.Zero));
        var handler = new GetConsolidatedPayrollQueryHandler(reader.Object, tenant.Object, clock.Object);

        var ok = await handler.Handle(new GetConsolidatedPayrollQuery(), CancellationToken.None);
        ok.IsSuccess.Should().BeTrue();
        ok.Data!.Months.Should().HaveCount(9);
        ok.Data.PendingRuns.Should().Be(1);
        reader.Verify(r => r.RunsAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 1, 2 })), 202604, 202612, It.IsAny<CancellationToken>()));
        reader.Verify(r => r.PayslipsAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.Count == 0), It.IsAny<ConsolidatedPayslipCodes>(), It.IsAny<CancellationToken>()));

        var backwards = await handler.Handle(new GetConsolidatedPayrollQuery("2027-01"), CancellationToken.None);
        backwards.IsSuccess.Should().BeFalse();
        backwards.Message.Should().Be(ConsolidatedPayrollMessages.RangeBackwards);

        tenant.SetupGet(t => t.AllowedCompanyIds).Returns(Array.Empty<int>());
        (await handler.Handle(new GetConsolidatedPayrollQuery(), CancellationToken.None)).Message.Should().Be(ConsolidatedPayrollMessages.NoCompany);
    }
}
