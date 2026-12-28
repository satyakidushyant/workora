using System.IO.Compression;
using System.Text;
using FluentAssertions;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Xunit;

using Workora.Application.Features.Companies.Common;
using Workora.Application.UnitTests.Features.Companies;

namespace Workora.Application.UnitTests.Features.Payroll;

public class PayslipArchiveTests
{
    private static PayslipArchiveRun Run(PayrollRunType type = PayrollRunType.Regular, string currency = "INR", string? logo = null, string? reason = null) =>
        new(42, FakeEntityIdResolver.Uuid(42), 1, 2026, 11, PayrollStatus.Approved, type, reason,
            new PayslipIssuer("Acme & Sons", "12 MG Road, Pune", "hr@acme.test", null, null, "GSTIN1", null, logo, currency));

    private static PayslipArchiveSlip Slip(string code = "E001", string name = "Asha Rao", decimal net = 42300.50m) =>
        new(code, name, "Engineer", "Engineering", new DateOnly(2024, 4, 1), 30, 0, 50000m, 7699.50m, net, PaymentStatus.Pending, null,
            new[]
            {
                new PayslipArchiveLine("Basic", ComponentType.Earning, 30000m),
                new PayslipArchiveLine("HRA", ComponentType.Earning, 20000m),
                new PayslipArchiveLine("Provident Fund", ComponentType.Deduction, 3600m),
            });

    [Theory]
    [InlineData(0, "Rupees Zero Only")]
    [InlineData(42300.50, "Rupees Forty-Two Thousand Three Hundred and Fifty Paise Only")]
    [InlineData(12345678, "Rupees One Crore Twenty-Three Lakh Forty-Five Thousand Six Hundred Seventy-Eight Only")]
    [InlineData(100000, "Rupees One Lakh Only")]
    [InlineData(19.05, "Rupees Nineteen and Five Paise Only")]
    public void Amounts_are_written_in_words_the_indian_way(decimal amount, string expected) =>
        AmountInWords.Rupees(amount).Should().Be(expected);

    [Fact]
    public void A_negative_amount_has_no_words() => AmountInWords.Rupees(-1m).Should().BeNull();

    [Fact]
    public void Rupees_use_indian_grouping_and_other_currencies_their_code()
    {
        PayslipArchive.Money(123456.5m, "INR").Should().Be("₹1,23,456.50");
        PayslipArchive.Money(1000m, "usd").Should().Be("USD 1,000.00");
    }

    [Fact]
    public void File_names_are_slugs_and_duplicates_are_numbered()
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "index.html" };
        PayslipArchive.FileName(Slip("E001", "Asha Rao"), taken).Should().Be("e001-asha-rao.html");
        PayslipArchive.FileName(Slip("E001", "Asha  Rao!"), taken).Should().Be("e001-asha-rao-2.html");
        PayslipArchive.FileName(Slip("", "**"), taken).Should().Be("payslip.html");
    }

    [Fact]
    public void Zip_names_carry_the_period_and_mark_off_cycle_runs()
    {
        PayslipArchive.ZipName(Run()).Should().Be("payslips-2026-11.zip");
        PayslipArchive.ZipName(Run(PayrollRunType.OffCycle)).Should().Be("payslips-2026-11-off-cycle-0000002a.zip");
    }

    [Fact]
    public void A_page_encodes_every_value()
    {
        var page = PayslipArchive.Page(Run(), Slip(name: "<script>alert(1)</script>"));
        page.Should().NotContain("<script>alert");
        page.Should().Contain("&lt;script&gt;alert(1)&lt;/script&gt;");
        page.Should().Contain("Acme &amp; Sons");
    }

    [Fact]
    public void A_page_shows_lines_totals_net_pay_and_words()
    {
        var page = PayslipArchive.Page(Run(), Slip());
        page.Should().Contain("Payslip &#183; November 2026");
        page.Should().Contain("Basic").And.Contain("Provident Fund").And.Contain("Engineering");
        page.Should().Contain("₹42,300.50");
        page.Should().Contain("Rupees Forty-Two Thousand Three Hundred and Fifty Paise Only");
        page.Should().Contain("Not paid yet");
    }

    [Fact]
    public void Words_are_left_out_for_other_currencies()
    {
        var page = PayslipArchive.Page(Run(currency: "USD"), Slip());
        page.Should().Contain("USD 42,300.50").And.NotContain("Rupees");
    }

    [Fact]
    public void Off_cycle_pages_say_so_with_the_reason()
    {
        var page = PayslipArchive.Page(Run(PayrollRunType.OffCycle, reason: "Diwali bonus"), Slip());
        page.Should().Contain("Off-cycle payslip &#183; November 2026").And.Contain("Diwali bonus");
    }

    [Fact]
    public void The_uploaded_logo_is_embedded_in_the_page()
    {
        PayslipArchive.Page(Run(), Slip()).Should().NotContain("class=\"logo\"");
        var logo = CompanyLogo.From(TestImages.Png(4, 3, alpha: true))!;
        PayslipArchive.Page(Run(), Slip(), logo).Should().Contain("<img class=\"logo\" src=\"data:image/png;base64,");
    }

    [Fact]
    public void An_indian_company_prints_its_registrations_and_others_their_tax_id()
    {
        var issuer = new PayslipIssuer("Acme", null, null, null, null, "ABCDE1234F", "U72200MH2020PTC123456", null, "INR", "PNEA12345B",
            "27ABCDE1234F1Z5", "MHPUN0012345000", "12345678901234567");
        PayslipArchive.IdLines(issuer).Should().Equal(
            "CIN U72200MH2020PTC123456 · PAN ABCDE1234F · TAN PNEA12345B",
            "GSTIN 27ABCDE1234F1Z5 · PF code MHPUN0012345000 · ESIC code 12345678901234567");
        PayslipArchive.IdLines(issuer with { Currency = "USD" }).Should().Equal("Tax ID ABCDE1234F · Registration U72200MH2020PTC123456");
        PayslipArchive.IdLines(issuer with { TaxId = null, RegistrationNumber = null, Tan = null, Gstin = null, PfEstablishmentCode = null,
            EsicEmployerCode = null }).Should().BeEmpty();
    }

    [Fact]
    public void The_zip_holds_a_page_and_a_pdf_per_payslip_and_an_index_with_totals()
    {
        var bytes = PayslipArchive.Build(Run(), new[] { Slip("E001", "Asha Rao"), Slip("E002", "Ravi Kumar", 10000m) });

        using var zip = new ZipArchive(new MemoryStream(bytes));
        zip.Entries.Select(e => e.FullName).Should().BeEquivalentTo("e001-asha-rao.html", "e001-asha-rao.pdf", "e002-ravi-kumar.html", "e002-ravi-kumar.pdf", "index.html");
        using var reader = new StreamReader(zip.GetEntry("index.html")!.Open(), Encoding.UTF8);
        var index = reader.ReadToEnd();
        index.Should().Contain("href=\"e001-asha-rao.html\"").And.Contain("href=\"e002-ravi-kumar.html\"").And.Contain("href=\"e002-ravi-kumar.pdf\"");
        index.Should().Contain("2 payslips").And.Contain("₹52,300.50");
    }
}
