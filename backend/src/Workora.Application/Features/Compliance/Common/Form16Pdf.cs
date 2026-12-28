using System.Globalization;
using Workora.Application.Common.Pdf;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>What Form 16 (Form 130 from the tax year 2026-27) shows for one employee and financial year, from the year's approved payroll.</summary>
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
/// <param name="EmployeeAddress">The employee's address, or null when not on file.</param>
/// <param name="SignatoryName">Who signs the certificate for the employer, or null when not set.</param>
/// <param name="SignatoryDesignation">The signatory's designation.</param>
/// <param name="PreparedOn">The day the copy was made.</param>
/// <param name="Missing">Months in service without approved payroll.</param>
/// <param name="Declaration">Where the employee's tax declaration stands, or null without one.</param>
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
    (int Year, int Month)? ThroughMonth,
    IReadOnlyList<(int Year, int Month)> Missing,
    TaxDeclarationStatus? Declaration,
    string? EmployeeAddress = null,
    string? SignatoryName = null,
    string? SignatoryDesignation = null,
    DateOnly? PreparedOn = null)
{
    /// <summary>True when every month is counted, so what is left to pay or due back can be worked out.</summary>
    public bool Complete => ThroughMonth == null && Missing.Count == 0;
}

/// <summary>A working copy of Form 16, or of Form 130 from the tax year 2026-27, as a PDF under the company's letterhead (FR-29.6, FR-06.7).</summary>
public static class Form16Pdf
{
    private const float Left = CompanyLetterhead.Left;
    private const float Right = CompanyLetterhead.Right;
    private const float Size = 9.5f;
    private const float Row = 14f;
    private const float Bottom = SimplePdf.PageHeight - 50f;

    /// <summary>"2026-27".</summary>
    public static string YearLabel(int start) => $"{start}-{(start + 1) % 100:D2}";

    /// <summary>The first tax year certified on Form 130 under the Income-tax Act, 2025.</summary>
    public const int Form130From = 2026;

    /// <summary>"Form 16", or "Form 130" from the tax year 2026-27.</summary>
    public static string FormName(int year) => year >= Form130From ? "Form 130" : "Form 16";

    /// <summary>"form130-2026-27-e001.pdf".</summary>
    public static string FileName(Form16Data d) =>
        $"{FormName(d.FinancialYear).Replace(" ", "").ToLowerInvariant()}-{YearLabel(d.FinancialYear)}-{System.Text.RegularExpressions.Regex.Replace(d.EmployeeCode.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-')}.pdf";

    private static string Rs(decimal value) => PayslipPdf.Money(Math.Round(value, 2, MidpointRounding.AwayFromZero), "INR");

    private static string Month((int Year, int Month) m) => $"{CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m.Month)} {m.Year}";

    private static string Date(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The file.</summary>
    public static byte[] Build(Form16Data d, CompanyLogo? logo = null)
    {
        var pdf = new SimplePdf();
        var act2025 = d.FinancialYear >= Form130From;
        var form = FormName(d.FinancialYear);
        // The section numbers are those of the 1961 Act, so Form 130 names the rules without them.
        string Law(string text, string section) => act2025 ? text : $"{text} {section}";
        var y = CompanyLetterhead.Draw(pdf, d.Employer, logo, $"{form} (working copy)",
            act2025 ? $"Tax Year {YearLabel(d.FinancialYear)}" : $"FY {YearLabel(d.FinancialYear)} · AY {YearLabel(d.FinancialYear + 1)}",
            d.ThroughMonth is { } m ? $"Year to date, up to {Month(m)}" : d.Missing.Count > 0 ? "Incomplete: months are missing" : null);
        y = Note(pdf, y, $"This is not the tax certificate. It is worked out from this company's payroll, to check against the {form} with the deposit "
            + "details, which the employer downloads from TRACES.") + 6;
        if (d.Missing.Count > 0)
        {
            y = Note(pdf, y, $"No approved payroll for {string.Join(", ", d.Missing.Select(Month))}. The amounts below leave those months out.", bold: true) + 6;
        }

        // ----- Part A -----
        y = Heading(pdf, y + 8, act2025 ? "Part A - Employer and employee" : "Part A - Tax deducted at source on salary");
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
        y2 = Address(pdf, y2, mid, "Address of employee", d.EmployeeAddress);
        y = Address(pdf, y, Left, "Address of employer", d.Employer.Address);
        y = Math.Max(y, y2) + 6;
        if (act2025) y = Heading(pdf, y + 6, "Part B - Salary paid and tax deducted");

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

        // ----- Computation -----
        var t = d.Tax;
        var old = t.Regime == TaxRegime.Old;
        y = Room(pdf, y + 8, Row * 20);
        y = Heading(pdf, y, $"{(act2025 ? "Part C, Annexure I - Taxable income and tax" : "Part B - Details of salary paid and tax deducted")} ({(old ? "old" : "new")} tax regime)");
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
        if (old) lines.Add(($"{n++}. {Law("Less: HRA exempt", "under section 10(13A)")}", t.HraExemption, false, 0));
        lines.Add(($"{n++}. {Law("Less: Standard deduction", "under section 16(ia)")}", t.StandardDeduction, false, 0));
        if (old) lines.Add(($"{n}. {Law("Less: Professional tax", "under section 16(iii)")}", t.ProfessionalTax, false, 0));
        lines.Add(("Income chargeable under the head \"Salaries\"", t.Salaries, true, 0));
        if (old)
        {
            lines.Add((Law("Less: Interest on housing loan", "under section 24(b)"), t.HomeLoanInterest, false, 0));
            lines.Add((Law("Less: Deductions", "under Chapter VI-A"), null, false, 0));
            lines.Add((act2025 ? "(a) Investments (section 80C earlier)" : "(a) Section 80C", t.Section80C, false, 1));
            lines.Add((act2025 ? "(b) Health insurance (section 80D earlier)" : "(b) Section 80D", t.Section80D, false, 1));
            lines.Add(("(c) Other deductions", t.Other, false, 1));
        }

        lines.Add(("Total taxable income", t.Taxable, true, 0));
        lines.Add(("Tax on total income", t.SlabTax, false, 0));
        lines.Add((Law("Less: Rebate", "under section 87A"), t.Rebate, false, 0));
        lines.Add(("Add: Surcharge", t.Surcharge, false, 0));
        lines.Add(("Add: Health and education cess", t.Cess, false, 0));
        lines.Add((d.Complete ? "Tax payable" : "Tax on the pay shown", t.Total, true, 0));
        lines.Add((d.Complete ? "Less: Tax deducted at source" : "Tax deducted at source so far", d.Deducted, false, 0));
        if (d.DeductedElsewhere > 0) lines.Add((d.Complete ? "Less: Tax deducted by other employers in the year" : "Tax deducted by other employers in the year", d.DeductedElsewhere, false, 0));
        var balance = t.Total - d.Deducted - d.DeductedElsewhere;
        if (d.Complete) lines.Add((balance >= 0 ? "Balance tax payable" : "Tax deducted in excess (refundable)", Math.Abs(balance), true, 0));

        foreach (var (label, amount, bold, indent) in lines)
        {
            y = Room(pdf, y, Row);
            pdf.Text(Left + 8 + indent * 16, y, label, Size, bold: bold);
            if (amount.HasValue) pdf.TextRight(Right - 8, y, Rs(amount.Value), Size, bold: bold);
            y += Row;
        }

        y += 6;
        var declaration = d.Declaration switch
        {
            null => "There is no tax declaration for the year, so the new tax regime applies.",
            TaxDeclarationStatus.Verified => "The employee's tax declaration is counted as HR verified it.",
            TaxDeclarationStatus.Submitted => "The employee's tax declaration is counted as submitted; HR has not verified it.",
            _ => "HR sent the employee's tax declaration back, so the new tax regime applies."
        };
        if (string.IsNullOrWhiteSpace(d.EmployeePan))
        {
            y = Note(pdf, y, "The employee's PAN is not on file. Until it is, payroll deducts at least 20% of taxable income above the tax-free slab, "
                + "which can be more than the tax worked out above.");
        }

        y = Note(pdf, y, d.Complete ? declaration
            : $"{declaration} Whether tax is still due or was deducted in excess is known only when every month of the year is paid.");

        // ----- Who signs the certificate; this copy is never signed. -----
        y = Room(pdf, y + 14, 44);
        Facts(pdf, y, Left, new[]
        {
            ("Person responsible for deducting tax", d.SignatoryName is { } who ? $"{who}, {d.SignatoryDesignation}" : "Not set on the company profile")
        });
        if (d.PreparedOn is { } on) Facts(pdf, y, mid, new[] { ("Working copy made on (not signed)", Date(on)) });
        return pdf.ToBytes($"{form} working copy {YearLabel(d.FinancialYear)} - {d.EmployeeName}");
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

    // An address may have several lines and be long, so it wraps where the other facts are cut to one line.
    private static float Address(SimplePdf pdf, float y, float x, string label, string? address)
    {
        pdf.Text(x, y, label, 8, gray: 0.45f);
        y += 11;
        var text = string.IsNullOrWhiteSpace(address) ? "Not on file" : System.Text.RegularExpressions.Regex.Replace(address.Trim(), "\\s+", " ");
        foreach (var line in CompanyLetterhead.WrapWords(text, (Right - Left) / 2 - 12, Size, true))
        {
            pdf.Text(x, y, line, Size, bold: true);
            y += 12;
        }

        return y + 3;
    }

    private static float Note(SimplePdf pdf, float y, string text, bool bold = false)
    {
        foreach (var line in CompanyLetterhead.WrapWords(text, Right - Left, 8.5f))
        {
            y = Room(pdf, y, 12);
            pdf.Text(Left, y, line, 8.5f, bold: bold, gray: bold ? 0f : 0.4f);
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
