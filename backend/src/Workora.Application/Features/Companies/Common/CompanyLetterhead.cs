using Workora.Application.Common.Pdf;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Companies.Common;

/// <summary>
/// The top of every company document (payslips, offer letters): logo, name, address, contacts and statutory registrations
/// on the left, the document's title on the right, then a rule (FR-06.7).
/// </summary>
public static class CompanyLetterhead
{
    /// <summary>Left margin.</summary>
    public const float Left = 40f;

    /// <summary>Right margin.</summary>
    public const float Right = SimplePdf.PageWidth - 40f;

    private const float LogoMaxWidth = 110;
    private const float LogoMaxHeight = 52;

    /// <summary>The issuer details of <paramref name="company"/>.</summary>
    public static PayslipIssuer IssuerOf(Company company) =>
        new(company.Name, company.Address, company.Email, company.Phone, company.Website, company.TaxId, company.RegistrationNumber,
            company.LogoFileKey, company.Currency, company.Tan, company.Gstin, company.PfEstablishmentCode, company.EsicEmployerCode);

    /// <summary>Draws the letterhead on the current page and returns where the document's body starts.</summary>
    public static float Draw(SimplePdf pdf, PayslipIssuer issuer, CompanyLogo? logo, string title, string subtitle, string? note = null)
    {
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
        pdf.TextRight(Right, y + 16, subtitle, 10, gray: 0.4f);
        if (!string.IsNullOrWhiteSpace(note))
        {
            pdf.TextRight(Right, y + 30, SimplePdf.Fit(note.Trim(), 170, 9), 9, gray: 0.4f);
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
        return y + 20;
    }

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

    /// <summary>Plain text broken into lines of at most <paramref name="width"/> at spaces (a word too long on its own is cut later).</summary>
    public static IEnumerable<string> WrapWords(string text, float width, float size, bool bold = false)
    {
        var current = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var joined = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && SimplePdf.Width(joined, size, bold) > width)
            {
                yield return current;
                current = word;
            }
            else
            {
                current = joined;
            }
        }

        if (current.Length > 0) yield return current;
    }
}
