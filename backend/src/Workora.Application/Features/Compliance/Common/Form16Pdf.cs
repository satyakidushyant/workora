using System.Globalization;
using Workora.Application.Common.Pdf;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>What Form 16 shows for one employee and financial year, from the year's approved payroll.</summary>
/// <param name="Employer">The issuing company.</param>
/// <param name="EmployeeName">The employee.</param>
/// <param name="EmployeeCode">Their code.</param>
/// <param name="EmployeePan">Their PAN, if on file.</param>
/// <param name="FinancialYear">The year it starts in.</param>
/// <param name="From">First day with this employer in the year.</param>
/// <param name="To">Last day with this employer in the year.</param>
/// <param name="Quarters">Pay and tax deducted in each quarter, April-June first.</param>
/// <param name="Pay">This company's pay for the year.</param>
/// <param name="Tax">The year's tax worked out.</param>
/// <param name="Deducted">Tax deducted at source in the year.</param>
/// <param name="DeductedElsewhere">Tax deducted in the year by an earlier employer, or by another company of the organization.</param>
/// <param name="ThroughMonth">The last month counted when the year is not over yet, else null.</param>
public sealed record Form16Data(
    PayslipIssuer Employer,
    string EmployeeName,
    string EmployeeCode,
    string? EmployeePan,
    int FinancialYear,
    DateOnly From,
    DateOnly To,
    IReadOnlyList<(decimal Paid, decimal Tds)> Quarters,
    IncomeTax.Pay Pay,
    IncomeTax.Computation Tax,
    decimal Deducted,
    decimal DeductedElsewhere,
    (int Year, int Month)? ThroughMonth);

/// <summary>Form 16 (Part A and Part B) as a PDF under the company's letterhead (FR-29.6, FR-06.7).</summary>
public static class Form16Pdf
{
    private const float Left = CompanyLetterhead.Left;
    private const float Right = CompanyLetterhead.Right;
    private const float Size = 9.5f;
    private const float Row = 14f;
    private const float Bottom = SimplePdf.PageHeight - 50f;

    /// <summary>"2026-27".</summary>
    public static string YearLabel(int start) => $"{start}-{(start + 1) % 100:D2}";

    /// <summary>"form16-2026-27-e001.pdf".</summary>
    public static string FileName(Form16Data d) =>
        $"form16-{YearLabel(d.FinancialYear)}-{System.Text.RegularExpressions.Regex.Replace(d.EmployeeCode.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-')}.pdf";

    private static string Rs(decimal value) => PayslipPdf.Money(Math.Round(value, 2, MidpointRounding.AwayFromZero), "INR");

    private static string Date(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The file.</summary>
    public static byte[] Build(Form16Data d, CompanyLogo? logo = null)
    {
        var pdf = new SimplePdf();
        var y = CompanyLetterhead.Draw(pdf, d.Employer, logo, "Form 16", $"FY {YearLabel(d.FinancialYear)} · AY {YearLabel(d.FinancialYear + 1)}",
            d.ThroughMonth is { } m ? $"Year to date, up to {CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m.Month)} {m.Year}" : null);

        // ----- Part A -----
        y = Heading(pdf, y, "Part A - Certificate of tax deducted at source on salary");
        var mid = Left + (Right - Left) / 2;
        var top = y;
        y = Facts(pdf, top, Left, new[]
        {
            ("Employer", d.Employer.Name), ("TAN of employer", d.Employer.Tan ?? ""), ("PAN of employer", d.Employer.TaxId ?? "")
        });
        var y2 = Facts(pdf, top, mid, new[]
        {
            ("Employee", $"{d.EmployeeName} ({d.EmployeeCode})"), ("PAN of employee", d.EmployeePan ?? "Not on file"),
            ("Period with employer", $"{Date(d.From)} to {Date(d.To)}")
        });
        y = Math.Max(y, y2) + 6;

        var cols = new[] { Left + 8, Left + 150, Right - 160, Right - 8 };
        pdf.Fill(Left, y - 11, Right - Left, Row + 2);
        pdf.Text(cols[0], y, "Quarter", Size, bold: true);
        pdf.Text(cols[1], y, "Period", Size, bold: true);
        pdf.TextRight(cols[2], y, "Amount paid", Size, bold: true);
        pdf.TextRight(cols[3], y, "Tax deducted", Size, bold: true);
        y += Row + 2;
        var periods = new[] { "April to June", "July to September", "October to December", "January to March" };
        for (var q = 0; q < 4; q++)
        {
            var (paid, tds) = d.Quarters[q];
            pdf.Text(cols[0], y, $"Q{q + 1}", Size);
            pdf.Text(cols[1], y, periods[q], Size);
            pdf.TextRight(cols[2], y, Rs(paid), Size);
            pdf.TextRight(cols[3], y, Rs(tds), Size);
            y += Row;
        }

        pdf.Line(Left, y - 9, Right, y - 9);
        pdf.Text(cols[0], y + 2, "Total", Size, bold: true);
        pdf.TextRight(cols[2], y + 2, Rs(d.Quarters.Sum(x => x.Paid)), Size, bold: true);
        pdf.TextRight(cols[3], y + 2, Rs(d.Quarters.Sum(x => x.Tds)), Size, bold: true);
        y += Row + 6;
        y = Note(pdf, y, "Prepared from this company's payroll. The certificate under section 203 with challan and deposit details is issued from the "
            + "TRACES portal; check these figures against it.");

        // ----- Part B -----
        var t = d.Tax;
        var old = t.Regime == TaxRegime.Old;
        y = Room(pdf, y + 8, Row * 20);
        y = Heading(pdf, y, $"Part B - Details of salary paid and tax deducted ({(old ? "old" : "new")} tax regime)");
        var lines = new List<(string Label, decimal? Amount, bool Bold, int Indent)>
        {
            ("1. Gross salary", d.Pay.Wages, true, 0),
            ("(a) Basic", d.Pay.Basic, false, 1),
            ("(b) House rent allowance", d.Pay.Hra, false, 1),
            ("(c) Other pay and allowances", Math.Max(0m, d.Pay.Wages - d.Pay.Basic - d.Pay.Hra), false, 1),
        };
        var n = 2;
        var elsewhere = t.Wages - d.Pay.Wages + t.EarlierIncome;
        if (elsewhere > 0) lines.Add(($"{n++}. Add: Salary from other employers in the year", elsewhere, false, 0));
        if (t.NonTaxable > 0) lines.Add(($"{n++}. Less: Pay that is not taxable", t.NonTaxable, false, 0));
        if (old) lines.Add(($"{n++}. Less: HRA exempt under section 10(13A)", t.HraExemption, false, 0));
        lines.Add(($"{n++}. Less: Standard deduction under section 16(ia)", t.StandardDeduction, false, 0));
        if (old) lines.Add(($"{n}. Less: Professional tax under section 16(iii)", t.ProfessionalTax, false, 0));
        lines.Add(("Income chargeable under the head \"Salaries\"", t.Salaries, true, 0));
        if (old)
        {
            lines.Add(("Less: Interest on housing loan under section 24(b)", t.HomeLoanInterest, false, 0));
            lines.Add(("Less: Deductions under Chapter VI-A", null, false, 0));
            lines.Add(("(a) Section 80C", t.Section80C, false, 1));
            lines.Add(("(b) Section 80D", t.Section80D, false, 1));
            lines.Add(("(c) Other deductions", t.Other, false, 1));
        }

        lines.Add(("Total taxable income", t.Taxable, true, 0));
        lines.Add(("Tax on total income", t.SlabTax, false, 0));
        lines.Add(("Less: Rebate under section 87A", t.Rebate, false, 0));
        lines.Add(("Add: Surcharge", t.Surcharge, false, 0));
        lines.Add(("Add: Health and education cess", t.Cess, false, 0));
        lines.Add(("Tax payable", t.Total, true, 0));
        lines.Add(("Less: Tax deducted at source", d.Deducted, false, 0));
        if (d.DeductedElsewhere > 0) lines.Add(("Less: Tax deducted by other employers in the year", d.DeductedElsewhere, false, 0));
        var balance = t.Total - d.Deducted - d.DeductedElsewhere;
        lines.Add((balance >= 0 ? "Balance tax payable" : "Tax deducted in excess (refundable)", Math.Abs(balance), true, 0));

        foreach (var (label, amount, bold, indent) in lines)
        {
            y = Room(pdf, y, Row);
            pdf.Text(Left + 8 + indent * 16, y, label, Size, bold: bold);
            if (amount.HasValue) pdf.TextRight(Right - 8, y, Rs(amount.Value), Size, bold: bold);
            y += Row;
        }

        y += 6;
        Note(pdf, y, d.ThroughMonth.HasValue
            ? "The financial year is not over: this shows the approved payroll so far, and the tax payable on that pay only."
            : "Worked out from the year's approved payroll and the employee's tax declaration as verified.");
        return pdf.ToBytes($"Form 16 {YearLabel(d.FinancialYear)} - {d.EmployeeName}");
    }

    private static float Heading(SimplePdf pdf, float y, string text)
    {
        y = Room(pdf, y, Row * 3);
        pdf.Text(Left, y, text, 11, bold: true);
        pdf.Line(Left, y + 5, Right, y + 5, 0.6f, 0.5f);
        return y + Row + 6;
    }

    private static float Facts(SimplePdf pdf, float y, float x, (string Label, string Value)[] facts)
    {
        var width = (Right - Left) / 2 - 12;
        foreach (var (label, value) in facts)
        {
            pdf.Text(x, y, label, 8, gray: 0.45f);
            pdf.Text(x, y + 11, SimplePdf.Fit(value, width, Size, true), Size, bold: true);
            y += 26;
        }

        return y;
    }

    private static float Note(SimplePdf pdf, float y, string text)
    {
        foreach (var line in CompanyLetterhead.WrapWords(text, Right - Left, 8.5f))
        {
            y = Room(pdf, y, 12);
            pdf.Text(Left, y, line, 8.5f, gray: 0.4f);
            y += 12;
        }

        return y;
    }

    private static float Room(SimplePdf pdf, float y, float needed)
    {
        if (y + needed <= Bottom) return y;
        pdf.NewPage();
        return 60f;
    }
}
