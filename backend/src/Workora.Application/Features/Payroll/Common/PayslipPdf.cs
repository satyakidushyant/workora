using System.Globalization;
using Workora.Application.Common.Pdf;
using Workora.Application.Features.Companies.Common;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// A payslip as a PDF file (FR-28.4): the issuing company's name, address and ids, the employee's details, the earnings and deductions
/// with their totals, net pay (in words for rupees) and whether it is paid, on A4. The rupee sign is written "Rs." because the standard PDF
/// fonts do not have it; the company's logo is left out (it lives on another server).
/// </summary>
public static class PayslipPdf
{
    private const float LogoMaxWidth = 110;
    private const float LogoMaxHeight = 52;
    private const float Left = 40f, Right = SimplePdf.PageWidth - 40f, Column = 250f, Gap = 15f, Row = 15f;
    private const float Bottom = SimplePdf.PageHeight - 60f;
    private static readonly CultureInfo India = CultureInfo.GetCultureInfo("en-IN");

    /// <summary>"payslip-2026-11-e001-asha-rao.pdf"; off-cycle runs add their id.</summary>
    public static string FileName(PayslipArchiveRun run, PayslipArchiveSlip slip) =>
        $"payslip-{run.PeriodYear}-{run.PeriodMonth:D2}" + (run.RunType == PayrollRunType.OffCycle ? $"-off-cycle-{run.Id}" : "") + "-"
        + Path.GetFileNameWithoutExtension(PayslipArchive.FileName(slip, new HashSet<string>())) + ".pdf";

    /// <summary>"Rs. 1,23,456.00" for rupees, else "USD 1,23,456.00".</summary>
    public static string Money(decimal value, string currency) =>
        (PayslipArchive.IsRupee(currency) ? "Rs." : currency.Trim().ToUpperInvariant()) + " " + value.ToString("N2", India);

    /// <summary>The line split at its " · " separators into pieces that fit <paramref name="width"/> (a piece too long on its own is cut later).</summary>
    public static IEnumerable<string> Wrap(string line, float width, float size)
    {
        if (SimplePdf.Width(line, size) <= width) { yield return line; yield break; }
        var current = string.Empty;
        foreach (var piece in line.Split(" · "))
        {
            var joined = current.Length == 0 ? piece : current + " · " + piece;
            if (current.Length > 0 && SimplePdf.Width(joined, size) > width)
            {
                yield return current;
                current = piece;
            }
            else
            {
                current = joined;
            }
        }

        if (current.Length > 0) yield return current;
    }

    /// <summary>The file.</summary>
    public static byte[] Build(PayslipArchiveRun run, PayslipArchiveSlip slip, CompanyLogo? logo = null)
    {
        var issuer = run.Issuer;
        var month = PayslipArchive.Month(run);
        var title = run.RunType == PayrollRunType.OffCycle ? "Off-cycle payslip" : "Payslip";
        var pdf = new SimplePdf();

        // Logo and company on the left, the payslip's title and month on the right.
        var y = 56f;
        var textLeft = Left;
        if (logo?.Image is { } image)
        {
            var (w, h) = SimplePdf.FitImage(image, LogoMaxWidth, LogoMaxHeight);
            pdf.Image(image, Left, y - 14, w, h);
            textLeft = Left + w + 12;
        }

        var textWidth = 370 - (textLeft - Left);
        pdf.Text(textLeft, y, SimplePdf.Fit(issuer.Name, textWidth, 16, true), 16, bold: true);
        pdf.TextRight(Right, y, title, 13, bold: true);
        pdf.TextRight(Right, y + 16, month, 10, gray: 0.4f);
        if (run.RunType == PayrollRunType.OffCycle && !string.IsNullOrWhiteSpace(run.Reason))
        {
            pdf.TextRight(Right, y + 30, SimplePdf.Fit(run.Reason!.Trim(), 170, 9), 9, gray: 0.4f);
        }

        y += 17;
        // Below the title block the lines may run to the right margin; a long list of registrations wraps at its separators.
        var titleBottom = y + 14;
        foreach (var line in new[] { issuer.Address, PayslipArchive.Join(issuer.Phone, issuer.Email, issuer.Website) }.Concat(PayslipArchive.IdLines(issuer)))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            foreach (var part in Wrap(line!.Trim(), y > titleBottom ? Right - textLeft : textWidth, 9))
            {
                var width = y > titleBottom ? Right - textLeft : textWidth;
                pdf.Text(textLeft, y, SimplePdf.Fit(part, width, 9), 9, gray: 0.4f);
                y += 12;
            }
        }

        y = Math.Max(y, textLeft > Left ? 112f : 100f) + 2;
        pdf.Line(Left, y, Right, y, 1.2f, 0.1f);
        y += 20;

        // The employee.
        Fact(pdf, ref y, "Employee", slip.EmployeeName, "Employee code", slip.EmployeeCode);
        Fact(pdf, ref y, "Designation", slip.Designation, "Department", slip.Department);
        Fact(pdf, ref y, "Date of joining", slip.JoiningDate?.ToString("d MMM yyyy", CultureInfo.InvariantCulture), "Pay period", month);
        if (slip.PaidDays.HasValue) Fact(pdf, ref y, "Paid days", PayslipArchive.Days(slip.PaidDays.Value), "Loss of pay days", PayslipArchive.Days(slip.LopDays ?? 0));
        y += 12;

        // Earnings and deductions side by side.
        var earnings = slip.Lines.Where(l => l.Type == ComponentType.Earning).ToList();
        var deductions = slip.Lines.Where(l => l.Type != ComponentType.Earning).ToList();
        var second = Left + Column + Gap;
        Headers(pdf, y, false);
        y += Row + 4;
        var rows = Math.Max(Math.Max(earnings.Count, deductions.Count), 1);
        for (var i = 0; i < rows; i++)
        {
            if (y > Bottom - 40)
            {
                y = Continue(pdf, slip, month);
                Headers(pdf, y, true);
                y += Row + 4;
            }

            LineRow(pdf, Left, y, i < earnings.Count ? earnings[i] : null, i == 0 && earnings.Count == 0, issuer.Currency);
            LineRow(pdf, second, y, i < deductions.Count ? deductions[i] : null, i == 0 && deductions.Count == 0, issuer.Currency);
            y += Row;
        }

        pdf.Line(Left, y - 10, Left + Column, y - 10, 1f, 0.75f);
        pdf.Line(second, y - 10, second + Column, y - 10, 1f, 0.75f);
        y += 4;
        Total(pdf, Left, y, "Gross pay", slip.Gross, issuer.Currency);
        Total(pdf, second, y, "Total deductions", slip.Deductions, issuer.Currency);
        y += 26;

        // Net pay.
        if (y > Bottom - 90) y = Continue(pdf, slip, month);

        var words = PayslipArchive.IsRupee(issuer.Currency) ? AmountInWords.Rupees(slip.Net) : null;
        var boxHeight = words == null ? 40f : 54f;
        pdf.Fill(Left, y - 14, Right - Left, boxHeight);
        pdf.Text(Left + 12, y + 2, "Net pay", 9.5f, gray: 0.4f);
        pdf.TextRight(Right - 12, y + 6, Money(slip.Net, issuer.Currency), 16, bold: true);
        if (words != null) pdf.Text(Left + 12, y + 28, SimplePdf.Fit(words, Right - Left - 24, 9), 9, gray: 0.3f);
        y += boxHeight + 8;
        pdf.Text(Left, y, PayslipArchive.Payment(slip), 9.5f);

        Footer(pdf);
        return pdf.ToBytes($"{title} {month} {slip.EmployeeName}");
    }

    private static void Fact(SimplePdf pdf, ref float y, string label1, string? value1, string label2, string? value2)
    {
        pdf.Text(Left, y, label1, 9.5f, gray: 0.45f);
        pdf.Text(Left + 95, y, SimplePdf.Fit(value1 ?? "—", 160, 9.5f), 9.5f);
        pdf.Text(Left + Column + Gap, y, label2, 9.5f, gray: 0.45f);
        pdf.Text(Left + Column + Gap + 95, y, SimplePdf.Fit(value2 ?? "—", 155, 9.5f), 9.5f);
        y += Row;
    }

    private static void Headers(SimplePdf pdf, float y, bool continued)
    {
        foreach (var (x, name) in new[] { (Left, "Earnings"), (Left + Column + Gap, "Deductions") })
        {
            pdf.Fill(x, y - 11, Column, 16);
            pdf.Text(x + 6, y, continued ? name + " (continued)" : name, 9.5f, bold: true);
            pdf.TextRight(x + Column - 6, y, "Amount", 9.5f, bold: true);
        }
    }

    private static void LineRow(SimplePdf pdf, float x, float y, PayslipArchiveLine? line, bool none, string currency)
    {
        if (line != null)
        {
            var amount = Money(line.Amount, currency);
            pdf.Text(x + 6, y, SimplePdf.Fit(line.Name, Column - 18 - SimplePdf.Width(amount, 9.5f), 9.5f), 9.5f);
            pdf.TextRight(x + Column - 6, y, amount, 9.5f);
        }
        else if (none)
        {
            pdf.Text(x + 6, y, "None", 9.5f, gray: 0.5f);
        }

        if (line != null || none) pdf.Line(x, y + 4, x + Column, y + 4, 0.4f, 0.88f);
    }

    private static void Total(SimplePdf pdf, float x, float y, string label, decimal amount, string currency)
    {
        pdf.Text(x + 6, y, label, 9.5f, bold: true);
        pdf.TextRight(x + Column - 6, y, Money(amount, currency), 9.5f, bold: true);
    }

    /// <summary>Ends the page and starts the next with whose payslip it is; returns where to write next.</summary>
    private static float Continue(SimplePdf pdf, PayslipArchiveSlip slip, string month)
    {
        Footer(pdf);
        pdf.NewPage();
        pdf.Text(Left, 40, SimplePdf.Fit($"{slip.EmployeeName} · {month} (continued)", Right - Left, 9), 9, gray: 0.45f);
        return 66f;
    }

    private static void Footer(SimplePdf pdf) =>
        pdf.TextCenter(SimplePdf.PageWidth / 2, SimplePdf.PageHeight - 36, "This is a computer-generated payslip and needs no signature.", 8, gray: 0.55f);
}
