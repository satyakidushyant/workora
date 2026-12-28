using FluentAssertions;
using Moq;
using Workora.Application.Common;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.Handlers;
using Workora.Application.Features.Compliance.Queries;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.UnitTests.Common;
using Workora.Application.UnitTests.Features.Companies;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.UnitTests.Features.Compliance;

/// <summary>Form 16 / Form 130 and the statutory exports' registration checks (FR-29.6).</summary>
public class Form16Tests
{
    private static readonly IncomeTax.Pay Year = new(1_800_000m, 720_000m, 288_000m, 2_500m);

    [Theory]
    [InlineData(TaxRegime.New, 500_000)]
    [InlineData(TaxRegime.New, 1_250_000)]
    [InlineData(TaxRegime.New, 1_800_000)]
    [InlineData(TaxRegime.New, 6_000_000)]
    [InlineData(TaxRegime.Old, 450_000)]
    [InlineData(TaxRegime.Old, 1_800_000)]
    [InlineData(TaxRegime.Old, 12_000_000)]
    public void The_breakdown_adds_up_to_the_tax_payroll_deducts(TaxRegime regime, int wages)
    {
        var pay = new IncomeTax.Pay(wages, wages * 0.4m, wages * 0.16m, 2_500m);
        var declared = new IncomeTax.Declared(150_000m, 25_000m, 300_000m, 100_000m, 10_000m);
        var c = IncomeTax.Compute(regime, pay, declared);

        c.Taxable.Should().Be(IncomeTax.Taxable(regime, pay, declared));
        c.Total.Should().Be(IncomeTax.AnnualTax(regime, c.Taxable));
        Math.Round(c.SlabTax - c.Rebate + c.Surcharge + c.Cess, 0, MidpointRounding.AwayFromZero).Should().Be(c.Total);
    }

    [Fact]
    public void Under_the_old_regime_every_deduction_shows()
    {
        var c = IncomeTax.Compute(TaxRegime.Old, Year, new IncomeTax.Declared(200_000m, 25_000m, 360_000m, 250_000m, 0m));
        c.Should().Match<IncomeTax.Computation>(x => x.StandardDeduction == 50_000m && x.ProfessionalTax == 2_500m && x.Section80C == 150_000m
            && x.Section80D == 25_000m && x.HomeLoanInterest == 200_000m && x.HraExemption == 288_000m);
        c.Taxable.Should().Be(1_800_000m - 50_000m - 2_500m - 150_000m - 25_000m - 200_000m - 288_000m);

        var n = IncomeTax.Compute(TaxRegime.New, Year, new IncomeTax.Declared(200_000m, 25_000m, 360_000m, 250_000m, 0m));
        n.Should().Match<IncomeTax.Computation>(x => x.StandardDeduction == 75_000m && x.HraExemption == 0 && x.Section80C == 0 && x.Taxable == 1_725_000m);
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(6, 0)]
    [InlineData(7, 1)]
    [InlineData(12, 2)]
    [InlineData(1, 3)]
    [InlineData(3, 3)]
    public void Months_fall_in_their_quarter(int month, int quarter) => DownloadForm16QueryHandler.Quarter(month).Should().Be(quarter);

    private static Form16Data Data(TaxRegime regime, decimal deducted, (int, int)? through = null, int year = 2026,
        (int, int)[]? missing = null, TaxDeclarationStatus? declaration = TaxDeclarationStatus.Verified) => new(
        new PayslipIssuer("Acme India", "1 MG Road, Pune", null, null, null, "ABCDE1234F", null, null, "INR", "PNEA12345B"),
        "Asha Rao", "E001", "AAAPR1234C", year, new DateOnly(year, 6, 15), new DateOnly(year + 1, 3, 31),
        new[] { (300_000m, 20_000m), (450_000m, 30_000m), (450_000m, 30_000m), (600_000m, 40_000m) },
        Year, IncomeTax.Compute(regime, Year, new IncomeTax.Declared(150_000m, 25_000m, 360_000m, 0m, 0m)), deducted, 0m, through,
        missing ?? Array.Empty<(int, int)>(), declaration);

    private static string Text(Form16Data data) => string.Join("\n", CompanyLogoTests.Streams(Form16Pdf.Build(data)).Select(s => s.Text()));

    [Fact]
    public void Part_a_and_part_b_show_the_employer_the_quarters_and_the_computation()
    {
        var data = Data(TaxRegime.Old, 120_000m, year: 2025);
        var pdf = Form16Pdf.Build(data, CompanyLogo.From(TestImages.Png(100, 40)));
        var text = string.Join("\n", CompanyLogoTests.Streams(pdf).Take(2).Select(s => s.Text()));
        foreach (var expected in new[]
                 {
                     "(Form 16 \\(working copy\\))", "This is not the tax certificate", "FY 2025-26", "AY 2026-27", "(PNEA12345B)", "(ABCDE1234F)", "(AAAPR1234C)", "(15 Jun 2025 to 31 Mar 2026)",
                     "(January to March)", "(Rs. 18,00,000.00)", "(Rs. 1,20,000.00)", "old tax regime", "HRA exempt under section 10\\(13A\\)",
                     "(\\(a\\) Section 80C)", "(Rs. 1,50,000.00)", "TRACES", "(Total taxable income)"
                 })
        {
            text.Should().Contain(expected);
        }

        Form16Pdf.FileName(data).Should().Be("form16-2025-26-e001.pdf");
    }

    [Fact]
    public void From_2026_27_it_is_form_130_with_a_tax_year_and_no_1961_act_sections()
    {
        var data = Data(TaxRegime.Old, 120_000m);
        Text(data).Should().Contain("Form 130 \\(working copy\\)").And.Contain("Tax Year 2026-27").And.Contain("Part C, Annexure I")
            .And.NotContain("Form 16").And.NotContain("AY 20").And.NotContain("10\\(13A\\)").And.NotContain("87A").And.NotContain("Chapter VI-A");
        Form16Pdf.FileName(data).Should().Be("form130-2026-27-e001.pdf");
    }

    [Fact]
    public void It_shows_both_addresses_and_who_signs_the_certificate()
    {
        var data = Data(TaxRegime.New, 0m) with
        {
            EmployeeAddress = "Flat 4,\nRose Villa, Baner Road\nPune 411045", SignatoryName = "Meera Shah", SignatoryDesignation = "Finance Head", PreparedOn = new DateOnly(2027, 4, 2)
        };
        Text(data).Should().Contain("Flat 4, Rose Villa, Baner Road Pune 411045").And.Contain("Address of employer").And.Contain("Meera Shah, Finance Head")
            .And.Contain("not signed").And.Contain("2 Apr 2027");
        Text(Data(TaxRegime.New, 0m)).Should().Contain("Not on file").And.Contain("Not set on the company profile");
    }

    [Fact]
    public void It_says_when_the_pan_is_missing()
    {
        Text(Data(TaxRegime.New, 0m) with { EmployeePan = null }).Should().Contain("PAN is not on file").And.Contain("at least 20%");
        Text(Data(TaxRegime.New, 0m)).Should().NotContain("PAN is not on file");
    }

    [Fact]
    public void Missing_months_are_named_and_no_refund_is_claimed()
    {
        var text = Text(Data(TaxRegime.New, 900_000m, year: 2025, missing: new[] { (2025, 9), (2026, 3) }));
        text.Should().Contain("Incomplete").And.Contain("September 2025, March 2026").And.Contain("Tax on the pay shown")
            .And.NotContain("refundable").And.NotContain("Balance tax payable");
    }

    [Theory]
    [InlineData(TaxDeclarationStatus.Verified, "HR verified it")]
    [InlineData(TaxDeclarationStatus.Submitted, "HR has not verified it")]
    [InlineData(TaxDeclarationStatus.Rejected, "sent the employee's tax declaration back")]
    [InlineData(null, "There is no tax declaration")]
    public void It_says_where_the_declaration_stands(TaxDeclarationStatus? status, string expected) =>
        Text(Data(TaxRegime.New, 0m, declaration: status)).Should().Contain(expected);

    [Fact]
    public void Missing_months_count_only_the_time_in_service()
    {
        var paid = new HashSet<(int, int)> { (2025, 7), (2025, 9) };
        DownloadForm16QueryHandler.MissingMonths(2025, new DateOnly(2025, 6, 20), new DateOnly(2025, 10, 5), paid)
            .Should().Equal((2025, 6), (2025, 8), (2025, 10));
    }

    [Fact]
    public void The_new_regime_leaves_out_old_regime_lines_and_a_refund_is_named_once_the_year_is_complete()
    {
        var c = IncomeTax.Compute(TaxRegime.New, Year, null);
        var text = Text(Data(TaxRegime.New, c.Total + 5_000m));
        text.Should().Contain("new tax regime").And.NotContain("Section 80C").And.NotContain("10\\(13A\\)")
            .And.Contain("Tax deducted in excess \\(refundable\\)").And.Contain("(Rs. 5,000.00)");

        // Part of the way through a year the tax is on the pay so far, so nothing is called refundable.
        Text(Data(TaxRegime.New, c.Total + 5_000m, (2026, 11))).Should().Contain("Year to date, up to November 2026").And.NotContain("refundable");
    }

    [Fact]
    public async Task Support_staff_without_sensitive_access_and_years_without_rates_are_refused()
    {
        var tenant = new Mock<ITenantContext>();
        var handler = new DownloadForm16QueryHandler(new Mock<IEmployeeRepository>().Object, new Mock<IPayrollRepository>().Object,
            new Mock<ITaxDeclarationRepository>().Object, new Mock<ICompanyRepository>().Object, new Mock<ISelfServiceEmployeeResolver>().Object,
            new Mock<ICompanyLogoStore>().Object, new Mock<IDateTimeProvider>().Object, tenant.Object);
        var refused = await FluentActions.Awaiting(() => handler.Handle(new DownloadForm16Query(Guid.NewGuid(), 2025), CancellationToken.None))
            .Should().ThrowAsync<TenantAccessException>();
        refused.Which.StatusCode.Should().Be(403);

        tenant.Setup(t => t.CanViewSensitiveData).Returns(true);
        (await handler.Handle(new DownloadForm16Query(Guid.NewGuid(), 2024), CancellationToken.None)).Message.Should().Be(ComplianceMessages.Form16YearNotSupported);
    }

    [Fact]
    public async Task Form_16_needs_the_company_tan_and_pan()
    {
        var employee = Employee.Create(1, "E001", "Asha", "Rao", Domain.ValueObjects.EmailAddress.Create("asha@example.com"), null, "N1",
            new DateOnly(1990, 1, 1), Gender.Female, MaritalStatus.Single, new DateOnly(2024, 1, 1), 1, 1, 1);
        var employees = new Mock<IEmployeeRepository>();
        employees.Setup(e => e.GetByUuidAsync(FakeEntityIdResolver.Uuid(7), It.IsAny<CancellationToken>())).ReturnsAsync(employee);
        var companies = new Mock<ICompanyRepository>();
        companies.Setup(c => c.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Company.Create("Acme", "ACME"));
        var payroll = new Mock<IPayrollRepository>();
        var handler = new DownloadForm16QueryHandler(employees.Object, payroll.Object, new Mock<ITaxDeclarationRepository>().Object, companies.Object,
            new Mock<ISelfServiceEmployeeResolver>().Object, new Mock<ICompanyLogoStore>().Object, new Mock<IDateTimeProvider>().Object,
            Mock.Of<ITenantContext>(t => t.CanViewSensitiveData));

        (await handler.Handle(new DownloadForm16Query(FakeEntityIdResolver.Uuid(7), 2026), CancellationToken.None)).Message.Should().Be(ComplianceMessages.Form16MissingEmployerIds);
        payroll.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(StatutoryReturnKind.EpfEcr, ComplianceMessages.MissingPfEstablishmentCode)]
    [InlineData(StatutoryReturnKind.EsicMonthly, ComplianceMessages.MissingEsicEmployerCode)]
    [InlineData(StatutoryReturnKind.ProfessionalTax, ComplianceMessages.MissingPtRegistration)]
    public async Task A_return_is_refused_without_the_company_registration(StatutoryReturnKind kind, string message)
    {
        var tenant = new Mock<ITenantContext>();
        tenant.Setup(t => t.HasTenant).Returns(true);
        tenant.Setup(t => t.CompanyId).Returns(1);
        tenant.Setup(t => t.AllowedCompanyIds).Returns(new[] { 1 });
        var company = Company.Create("Acme", "ACME");
        var companies = new Mock<ICompanyRepository>();
        companies.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(company);
        var payroll = new Mock<IPayrollRepository>();
        var handler = new ExportStatutoryReturnQueryHandler(payroll.Object, tenant.Object, companies.Object, new FakeEntityIdResolver());

        (await handler.Handle(new ExportStatutoryReturnQuery(kind, 11, 2026, null), CancellationToken.None)).Message.Should().Be(message);
        payroll.VerifyNoOtherCalls();

        payroll.Setup(p => p.GetForStatutoryAsync(1, 11, 2026, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PayrollRun>());
        company.SetStatutoryIds(null, null, "MH/PUN/0012345/000", "12345678901234567", "PTR-27-1", "MH");
        (await handler.Handle(new ExportStatutoryReturnQuery(kind, 11, 2026, null), CancellationToken.None)).Message.Should().NotBe(message);
    }

    [Fact]
    public void The_file_is_named_with_the_registration()
    {
        var report = StatutoryRules.BuildReport(11, 2026, []);
        var row = new Workora.Application.Features.Compliance.DTOs.StatutoryRowDto(FakeEntityIdResolver.Uuid(1), FakeEntityIdResolver.Uuid(1), "E1", "Asha Rao", null, "100000000001", null, 30, 30, null,
            20000m, 10000m, 10000m, 1200m, 833m, 367m, 0m, 0m, 200m, 0m, 0m);
        var with = report with { Rows = new[] { row } };
        ExportStatutoryReturnQueryHandler.BuildEcr(with, "MH/PUN/0012345/000").Data!.FileName.Should().Be("EPF_ECR_MHPUN0012345000_2026_11.txt");
        ExportStatutoryReturnQueryHandler.BuildPt(with, "PTR-27-1").Data!.FileName.Should().Be("PT_PTR271_2026_11.csv");
    }
}
