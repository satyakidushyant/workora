using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Workora.Application.Common.Pdf;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.UnitTests.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Xunit;

namespace Workora.Application.UnitTests.Features.Payroll;

public class PayslipPdfTests
{
    private static PayslipArchiveRun Run(PayrollRunType type = PayrollRunType.Regular, string currency = "INR", string? reason = null) =>
        new(42, FakeEntityIdResolver.Uuid(42), 1, 2026, 11, PayrollStatus.Approved, type, reason,
            new PayslipIssuer("Acme & Sons (Pune)", "12 MG Road, Pune", "hr@acme.test", null, null, "GSTIN1", null, null, currency));

    private static PayslipArchiveSlip Slip(string name = "Asha Rao", IReadOnlyList<PayslipArchiveLine>? lines = null) =>
        new("E001", name, "Engineer", "Engineering", new DateOnly(2024, 4, 1), 30, 0, 50000m, 7699.50m, 42300.50m, PaymentStatus.Paid,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            lines ?? new[]
            {
                new PayslipArchiveLine("Basic", ComponentType.Earning, 30000m),
                new PayslipArchiveLine("HRA", ComponentType.Earning, 20000m),
                new PayslipArchiveLine("Provident Fund", ComponentType.Deduction, 3600m),
            });

    private static string Raw(byte[] pdf) => Encoding.Latin1.GetString(pdf);

    /// <summary>Every page's drawing commands, inflated.</summary>
    private static List<string> Pages(byte[] pdf)
    {
        var raw = Raw(pdf);
        var pages = new List<string>();
        foreach (Match m in Regex.Matches(raw, @"/Length (\d+) /Filter /FlateDecode >>\nstream\n"))
        {
            var start = m.Index + m.Length;
            var length = int.Parse(m.Groups[1].Value);
            using var inflate = new ZLibStream(new MemoryStream(pdf, start, length), CompressionMode.Decompress);
            using var text = new StreamReader(inflate, Encoding.Latin1);
            pages.Add(text.ReadToEnd());
        }

        return pages;
    }

    [Fact]
    public void The_file_is_a_well_formed_pdf_whose_cross_references_point_at_its_objects()
    {
        var pdf = PayslipPdf.Build(Run(), Slip());
        var raw = Raw(pdf);

        raw.Should().StartWith("%PDF-1.4\n");
        raw.TrimEnd().Should().EndWith("%%EOF");

        var startxref = long.Parse(Regex.Match(raw, @"startxref\n(\d+)\n").Groups[1].Value);
        raw[(int)startxref..].Should().StartWith("xref\n");
        var offsets = Regex.Matches(raw[(int)startxref..], @"(\d{10}) 00000 n ").Select(m => int.Parse(m.Groups[1].Value)).ToList();
        offsets.Should().HaveCount(7, "catalog, pages, two fonts, info, one page and its content");
        for (var i = 0; i < offsets.Count; i++) raw[offsets[i]..].Should().StartWith($"{i + 1} 0 obj\n");
    }

    [Fact]
    public void The_page_shows_the_company_person_lines_and_net_pay()
    {
        var page = Pages(PayslipPdf.Build(Run(), Slip())).Single();

        page.Should().Contain(@"(Acme & Sons \(Pune\)) Tj");
        page.Should().Contain("(Asha Rao) Tj").And.Contain("(November 2026) Tj");
        page.Should().Contain("(Basic) Tj").And.Contain("(Provident Fund) Tj");
        page.Should().Contain("(Rs. 42,300.50) Tj");
        page.Should().Contain("(Rupees Forty-Two Thousand Three Hundred and Fifty Paise Only) Tj");
    }

    [Fact]
    public void Other_currencies_use_their_code_and_have_no_words()
    {
        var page = Pages(PayslipPdf.Build(Run(currency: "usd"), Slip())).Single();

        page.Should().Contain("(USD 42,300.50) Tj").And.NotContain("Rupees");
    }

    [Fact]
    public void An_off_cycle_payslip_says_so_and_gives_its_reason()
    {
        var page = Pages(PayslipPdf.Build(Run(PayrollRunType.OffCycle, reason: "Diwali bonus"), Slip())).Single();

        page.Should().Contain("(Off-cycle payslip) Tj").And.Contain("Diwali bonus");
    }

    [Fact]
    public void Many_lines_carry_over_to_a_second_page()
    {
        var lines = Enumerable.Range(1, 80).Select(i => new PayslipArchiveLine($"Allowance {i}", ComponentType.Earning, i)).ToList();

        var pages = Pages(PayslipPdf.Build(Run(), Slip(lines: lines)));

        pages.Should().HaveCountGreaterThan(1);
        pages[^1].Should().Contain("(Rs. 42,300.50) Tj");
        pages.Skip(1).Should().OnlyContain(p => p.Contains(@"(Asha Rao \267 November 2026 \(continued\)) Tj"));
        var all = string.Concat(pages);
        all.Should().Contain("(Allowance 1) Tj").And.Contain("(Allowance 80) Tj").And.Contain(@"(Earnings \(continued\)) Tj");
    }

    [Fact]
    public void Text_outside_the_font_is_escaped_or_replaced()
    {
        SimplePdf.Literal(@"a(b)c\d").Should().Be(@"(a\(b\)c\\d)");
        SimplePdf.Literal("José").Should().Be(@"(Jos\351)");
        SimplePdf.Literal("₹5").Should().Be("(Rs. 5)");
        SimplePdf.Literal("अ5").Should().Be("(?5)");
        PayslipPdf.Money(5m, "INR").Should().Be("Rs. 5.00");
    }

    [Fact]
    public void Long_text_is_cut_to_fit()
    {
        SimplePdf.Width("Hi", 10).Should().BeApproximately((722 + 222) / 100f, 0.01f);
        SimplePdf.Fit("Short", 100, 10).Should().Be("Short");

        var cut = SimplePdf.Fit(new string('W', 50), 60, 10);
        cut.Should().EndWith("...");
        SimplePdf.Width(cut, 10).Should().BeLessThanOrEqualTo(60);
    }

    [Fact]
    public void File_names_carry_the_month_and_the_person()
    {
        PayslipPdf.FileName(Run(), Slip()).Should().Be("payslip-2026-11-e001-asha-rao.pdf");
        PayslipPdf.FileName(Run(PayrollRunType.OffCycle), Slip()).Should().Be("payslip-2026-11-off-cycle-0000002a-e001-asha-rao.pdf");
    }
}
